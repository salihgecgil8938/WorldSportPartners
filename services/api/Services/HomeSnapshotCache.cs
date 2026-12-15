using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WorldSportPartners.Api.Controllers;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Services;

/// <summary>
/// Serves anonymous homepage payloads from memory. Reads never hit the DB when warm;
/// rebuild happens on explicit invalidation (profile/partnership changes) or safety TTL.
/// </summary>
public sealed class HomeSnapshotCache
{
    private const string HomeKey = "home:bundle";
    private const string UrgentKey = "home:urgent-teaser";

    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SemaphoreSlim _homeGate = new(1, 1);
    private readonly SemaphoreSlim _urgentGate = new(1, 1);

    public HomeSnapshotCache(IMemoryCache cache, IServiceScopeFactory scopeFactory)
    {
        _cache = cache;
        _scopeFactory = scopeFactory;
    }

    public async Task<object> GetStatsAsync(CancellationToken ct)
    {
        var bundle = await GetBundleAsync(ct);
        return bundle.Stats;
    }

    public async Task<object> GetHighlightsAsync(int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 25);
        var bundle = await GetBundleAsync(ct);
        return bundle.TrimHighlights(take);
    }

    public async Task<object> GetHomeAsync(int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 25);
        var bundle = await GetBundleAsync(ct);
        return new
        {
            stats = bundle.Stats,
            highlights = bundle.TrimHighlights(take),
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
            // Posts expire by clock — keep teaser briefly fresh without DB on every page load.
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

    public void InvalidateHome() => _cache.Remove(HomeKey);

    public void InvalidateUrgent() => _cache.Remove(UrgentKey);

    public void InvalidateAll()
    {
        InvalidateHome();
        InvalidateUrgent();
    }

    public Task WarmAsync(CancellationToken ct = default) => GetBundleAsync(ct);

    private async Task<HomeBundle> GetBundleAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(HomeKey, out HomeBundle? hit) && hit is not null)
            return hit;

        await _homeGate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(HomeKey, out hit) && hit is not null)
                return hit;

            var rebuilt = await RebuildHomeAsync(ct);
            _cache.Set(HomeKey, rebuilt, new MemoryCacheEntryOptions
            {
                // Safety net if a write path forgets to invalidate.
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
            });
            return rebuilt;
        }
        finally
        {
            _homeGate.Release();
        }
    }

    private async Task<HomeBundle> RebuildHomeAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var athletes = await db.UserProfiles.AsNoTracking()
            .CountAsync(p => p.IsActive && !p.IsAdmin && p.DeletedAt == null, ct);
        var countries = await db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 0, ct);
        var cities = await db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 1, ct);
        var sports = await db.Sports.AsNoTracking().CountAsync(s => s.IsActive, ct);
        var partnerships = await db.PartnerRequests.AsNoTracking()
            .CountAsync(r => r.Status == PartnerRequestStatus.Accepted, ct);

        var stats = (object)new
        {
            athletes,
            countries,
            cities,
            sports,
            partnerships,
            region = "world"
        };

        var baseQuery = db.UserProfiles.AsNoTracking()
            .Where(u => u.IsActive && !u.IsAdmin && u.DeletedAt == null);

        const int storeTake = 25;
        var latestAthletes = await ProjectMembers(
            baseQuery.Where(u => u.IsAthlete).OrderByDescending(u => u.CreatedAt).Take(storeTake), ct);
        var latestCoaches = await ProjectMembers(
            baseQuery.Where(u => u.IsCoach).OrderByDescending(u => u.CreatedAt).Take(storeTake), ct);
        var topAthletes = await ProjectMembers(
            baseQuery.Where(u => u.IsAthlete && u.RatingCount > 0)
                .OrderByDescending(u => u.OverallRating)
                .ThenByDescending(u => u.RatingCount)
                .ThenBy(u => u.DisplayName)
                .Take(storeTake), ct);
        var topCoaches = await ProjectMembers(
            baseQuery.Where(u => u.IsCoach && u.RatingCount > 0)
                .OrderByDescending(u => u.OverallRating)
                .ThenByDescending(u => u.RatingCount)
                .ThenBy(u => u.DisplayName)
                .Take(storeTake), ct);

        return new HomeBundle(stats, latestAthletes, latestCoaches, topAthletes, topCoaches);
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

    private sealed record HomeBundle(
        object Stats,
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
