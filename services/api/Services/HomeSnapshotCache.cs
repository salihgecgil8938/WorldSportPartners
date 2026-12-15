using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WorldSportPartners.Api.Controllers;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Services;

/// <summary>
/// Serves anonymous homepage payloads from memory. Catalog counts (countries/cities/sports)
/// stay cached for hours; member stats/highlights refresh on write invalidation.
/// </summary>
public sealed class HomeSnapshotCache
{
    private const string CatalogKey = "home:catalog";
    private const string MembersKey = "home:members";
    private const string UrgentKey = "home:urgent-teaser";

    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SemaphoreSlim _catalogGate = new(1, 1);
    private readonly SemaphoreSlim _membersGate = new(1, 1);
    private readonly SemaphoreSlim _urgentGate = new(1, 1);

    public HomeSnapshotCache(IMemoryCache cache, IServiceScopeFactory scopeFactory)
    {
        _cache = cache;
        _scopeFactory = scopeFactory;
    }

    public async Task<object> GetStatsAsync(CancellationToken ct)
    {
        var catalog = await GetCatalogAsync(ct);
        var members = await GetMembersAsync(ct);
        return BuildStats(catalog, members);
    }

    public async Task<object> GetHighlightsAsync(int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 25);
        var members = await GetMembersAsync(ct);
        return members.TrimHighlights(take);
    }

    public async Task<object> GetHomeAsync(int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 25);
        var catalogTask = GetCatalogAsync(ct);
        var membersTask = GetMembersAsync(ct);
        await Task.WhenAll(catalogTask, membersTask);
        var catalog = await catalogTask;
        var members = await membersTask;
        return new
        {
            stats = BuildStats(catalog, members),
            highlights = members.TrimHighlights(take),
        };
    }

    public async Task<object> GetUrgentTeaserAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(UrgentKey, out object? cached) && cached is not null)
            return cached;

        await _urgentGate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(UrgentKey, out cached) && cached is not null)
                return cached;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTimeOffset.UtcNow;
            var activeCount = await db.UrgentPartnerPosts.AsNoTracking()
                .CountAsync(p =>
                    p.CancelledAt == null &&
                    p.HiddenAt == null &&
                    p.ExpiresAt > now &&
                    p.UserProfile.IsActive &&
                    p.UserProfile.DeletedAt == null &&
                    !p.UserProfile.IsAdmin, ct);

            var payload = (object)new { activeCount };
            _cache.Set(UrgentKey, payload, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(45),
            });
            return payload;
        }
        finally
        {
            _urgentGate.Release();
        }
    }

    public void InvalidateHome() => _cache.Remove(MembersKey);

    public void InvalidateUrgent() => _cache.Remove(UrgentKey);

    public void InvalidateAll()
    {
        InvalidateHome();
        InvalidateUrgent();
        _cache.Remove(CatalogKey);
    }

    public async Task WarmAsync(CancellationToken ct = default)
    {
        await Task.WhenAll(GetCatalogAsync(ct), GetMembersAsync(ct));
    }

    private static object BuildStats(CatalogCounts catalog, MembersSnapshot members) => new
    {
        athletes = members.Athletes,
        countries = catalog.Countries,
        cities = catalog.Cities,
        sports = catalog.Sports,
        partnerships = members.Partnerships,
        region = "world"
    };

    private async Task<CatalogCounts> GetCatalogAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CatalogKey, out CatalogCounts? hit) && hit is not null)
            return hit;

        await _catalogGate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(CatalogKey, out hit) && hit is not null)
                return hit;

            // Parallel COUNT queries need separate contexts (DbContext is not thread-safe).
            var countriesTask = CountLocationsAsync(0, ct);
            var citiesTask = CountLocationsAsync(1, ct);
            var sportsTask = CountSportsAsync(ct);
            await Task.WhenAll(countriesTask, citiesTask, sportsTask);

            var catalog = new CatalogCounts(
                await countriesTask,
                await citiesTask,
                await sportsTask);

            _cache.Set(CatalogKey, catalog, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12),
            });
            return catalog;
        }
        finally
        {
            _catalogGate.Release();
        }
    }

    private async Task<MembersSnapshot> GetMembersAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(MembersKey, out MembersSnapshot? hit) && hit is not null)
            return hit;

        await _membersGate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(MembersKey, out hit) && hit is not null)
                return hit;

            var athletesTask = CountAthletesAsync(ct);
            var partnershipsTask = CountPartnershipsAsync(ct);
            var latestAthletesTask = LoadLatestAsync(athlete: true, ct);
            var latestCoachesTask = LoadLatestAsync(athlete: false, ct);
            var topAthletesTask = LoadTopAsync(athlete: true, ct);
            var topCoachesTask = LoadTopAsync(athlete: false, ct);

            await Task.WhenAll(
                athletesTask, partnershipsTask,
                latestAthletesTask, latestCoachesTask,
                topAthletesTask, topCoachesTask);

            var snapshot = new MembersSnapshot(
                await athletesTask,
                await partnershipsTask,
                await latestAthletesTask,
                await latestCoachesTask,
                await topAthletesTask,
                await topCoachesTask);

            _cache.Set(MembersKey, snapshot, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
            });
            return snapshot;
        }
        finally
        {
            _membersGate.Release();
        }
    }

    private async Task<int> CountLocationsAsync(int level, CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == level, ct);
    }

    private async Task<int> CountSportsAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Sports.AsNoTracking().CountAsync(s => s.IsActive, ct);
    }

    private async Task<int> CountAthletesAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.UserProfiles.AsNoTracking()
            .CountAsync(p => p.IsActive && !p.IsAdmin && p.DeletedAt == null, ct);
    }

    private async Task<int> CountPartnershipsAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.PartnerRequests.AsNoTracking()
            .CountAsync(r => r.Status == PartnerRequestStatus.Accepted, ct);
    }

    private async Task<List<HomeMemberDto>> LoadLatestAsync(bool athlete, CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var q = db.UserProfiles.AsNoTracking()
            .Where(u => u.IsActive && !u.IsAdmin && u.DeletedAt == null);
        q = athlete ? q.Where(u => u.IsAthlete) : q.Where(u => u.IsCoach);
        return await ProjectMembers(q.OrderByDescending(u => u.CreatedAt).Take(25), ct);
    }

    private async Task<List<HomeMemberDto>> LoadTopAsync(bool athlete, CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var q = db.UserProfiles.AsNoTracking()
            .Where(u => u.IsActive && !u.IsAdmin && u.DeletedAt == null && u.RatingCount > 0);
        q = athlete ? q.Where(u => u.IsAthlete) : q.Where(u => u.IsCoach);
        return await ProjectMembers(
            q.OrderByDescending(u => u.OverallRating)
                .ThenByDescending(u => u.RatingCount)
                .ThenBy(u => u.DisplayName)
                .Take(25),
            ct);
    }

    private static async Task<List<HomeMemberDto>> ProjectMembers(
        IQueryable<Domain.Entities.UserProfile> query,
        CancellationToken ct)
    {
        return await query
            .Select(u => new HomeMemberDto(
                u.Id,
                u.DisplayName,
                u.IsAthlete,
                u.IsCoach,
                u.OverallRating,
                u.RatingCount,
                u.CoachHourlyRate,
                u.CoachHourlyCurrency,
                u.CreatedAt,
                u.Location == null
                    ? null
                    : new FeedLocationDto(
                        u.Location.Id,
                        u.Location.NameEn,
                        u.Location.NameTr,
                        u.Location.Code,
                        u.Location.Level),
                u.SportProfiles.Select(sp => sp.Sport!.Name).FirstOrDefault(),
                u.SportProfiles.Select(sp => sp.Level).FirstOrDefault()))
            .ToListAsync(ct);
    }

    private sealed record CatalogCounts(int Countries, int Cities, int Sports);

    private sealed record MembersSnapshot(
        int Athletes,
        int Partnerships,
        List<HomeMemberDto> LatestAthletes,
        List<HomeMemberDto> LatestCoaches,
        List<HomeMemberDto> TopAthletes,
        List<HomeMemberDto> TopCoaches)
    {
        public object TrimHighlights(int take) => new
        {
            latestAthletes = LatestAthletes.Take(take).ToList(),
            latestCoaches = LatestCoaches.Take(take).ToList(),
            topAthletes = TopAthletes.Take(take).ToList(),
            topCoaches = TopCoaches.Take(take).ToList(),
        };
    }
}
