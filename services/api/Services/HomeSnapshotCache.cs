using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WorldSportPartners.Api.Controllers;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Services;

/// <summary>
/// Caches anonymous homepage payloads. Refreshes only when member/partnership
/// counts change (cheap COUNT checks), then keeps serving from memory.
/// </summary>
public sealed class HomeSnapshotCache
{
    private const string FingerprintKey = "home:fingerprint";
    private const string StatsKey = "home:stats";
    private const string HighlightsKey = "home:highlights";

    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public HomeSnapshotCache(IMemoryCache cache, IServiceScopeFactory scopeFactory)
    {
        _cache = cache;
        _scopeFactory = scopeFactory;
    }

    public async Task<object> GetStatsAsync(CancellationToken ct)
    {
        await EnsureFreshAsync(ct);
        if (_cache.TryGetValue(StatsKey, out object? stats) && stats is not null)
            return stats;
        await RebuildAsync(ct);
        return _cache.Get<object>(StatsKey)!;
    }

    public async Task<object> GetHighlightsAsync(int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 25);
        await EnsureFreshAsync(ct);

        // Always store the full 25-member snapshot; trim for smaller take values.
        if (!_cache.TryGetValue(HighlightsKey, out HomeHighlightsSnapshot? full) || full is null)
        {
            await RebuildAsync(ct);
            full = _cache.Get<HomeHighlightsSnapshot>(HighlightsKey);
        }

        if (full is null)
            return new { latestMembers = Array.Empty<HomeMemberDto>(), latestAthletes = Array.Empty<HomeMemberDto>(), latestCoaches = Array.Empty<HomeMemberDto>(), topAthletes = Array.Empty<HomeMemberDto>(), topCoaches = Array.Empty<HomeMemberDto>() };

        if (take >= 25)
            return full.ToResponse();

        return new
        {
            latestMembers = full.LatestMembers.Take(take).ToList(),
            latestAthletes = full.LatestAthletes.Take(Math.Min(take, 5)).ToList(),
            latestCoaches = full.LatestCoaches.Take(Math.Min(take, 5)).ToList(),
            topAthletes = full.TopAthletes.Take(Math.Min(take, 5)).ToList(),
            topCoaches = full.TopCoaches.Take(Math.Min(take, 5)).ToList(),
        };
    }

    private async Task EnsureFreshAsync(CancellationToken ct)
    {
        var current = await ReadFingerprintAsync(ct);
        if (_cache.TryGetValue(FingerprintKey, out string? cached)
            && cached == current
            && _cache.TryGetValue(StatsKey, out object? _)
            && _cache.TryGetValue(HighlightsKey, out HomeHighlightsSnapshot? _))
        {
            return;
        }

        await RebuildAsync(ct);
    }

    private async Task RebuildAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var current = await ReadFingerprintAsync(ct);
            if (_cache.TryGetValue(FingerprintKey, out string? cached)
                && cached == current
                && _cache.TryGetValue(StatsKey, out object? _)
                && _cache.TryGetValue(HighlightsKey, out HomeHighlightsSnapshot? _))
            {
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var athletes = await db.UserProfiles.AsNoTracking().CountAsync(p => p.IsActive && !p.IsAdmin && p.DeletedAt == null, ct);
            var countries = await db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 0, ct);
            var cities = await db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 1, ct);
            var sports = await db.Sports.AsNoTracking().CountAsync(s => s.IsActive, ct);
            var partnerships = await db.PartnerRequests.AsNoTracking()
                .CountAsync(r => r.Status == PartnerRequestStatus.Accepted, ct);

            var stats = new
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

            var latestMembers = await ProjectMembers(
                baseQuery.OrderByDescending(u => u.CreatedAt).Take(25), ct);

            var latestAthletes = await ProjectMembers(
                baseQuery.Where(u => u.IsAthlete).OrderByDescending(u => u.CreatedAt).Take(5), ct);

            var latestCoaches = await ProjectMembers(
                baseQuery.Where(u => u.IsCoach).OrderByDescending(u => u.CreatedAt).Take(5), ct);

            var topAthletes = await ProjectMembers(
                baseQuery.Where(u => u.IsAthlete && u.RatingCount > 0)
                    .OrderByDescending(u => u.OverallRating)
                    .ThenByDescending(u => u.RatingCount)
                    .ThenBy(u => u.DisplayName)
                    .Take(5), ct);

            var topCoaches = await ProjectMembers(
                baseQuery.Where(u => u.IsCoach && u.RatingCount > 0)
                    .OrderByDescending(u => u.OverallRating)
                    .ThenByDescending(u => u.RatingCount)
                    .ThenBy(u => u.DisplayName)
                    .Take(5), ct);

            var highlights = new HomeHighlightsSnapshot(
                latestMembers,
                latestAthletes,
                latestCoaches,
                topAthletes,
                topCoaches);

            var opts = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                SlidingExpiration = TimeSpan.FromMinutes(10),
            };

            _cache.Set(StatsKey, (object)stats, opts);
            _cache.Set(HighlightsKey, highlights, opts);
            _cache.Set(FingerprintKey, current, opts);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string> ReadFingerprintAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var members = await db.UserProfiles.AsNoTracking()
            .CountAsync(p => p.IsActive && !p.IsAdmin && p.DeletedAt == null, ct);
        var partnerships = await db.PartnerRequests.AsNoTracking()
            .CountAsync(r => r.Status == PartnerRequestStatus.Accepted, ct);
        long latestTick = 0;
        if (members > 0)
        {
            var latest = await db.UserProfiles.AsNoTracking()
                .Where(p => p.IsActive && !p.IsAdmin && p.DeletedAt == null)
                .MaxAsync(p => p.CreatedAt, ct);
            latestTick = latest.UtcTicks;
        }

        return $"{members}:{partnerships}:{latestTick}";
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
                u.SportProfiles
                    .Select(sp => (Guid?)sp.SportId)
                    .FirstOrDefault(),
                u.SportProfiles
                    .Select(sp => sp.Sport!.Name)
                    .FirstOrDefault(),
                u.SportProfiles
                    .Select(sp => sp.Level)
                    .FirstOrDefault()))
            .ToListAsync(ct);
    }
}

public sealed record HomeHighlightsSnapshot(
    List<HomeMemberDto> LatestMembers,
    List<HomeMemberDto> LatestAthletes,
    List<HomeMemberDto> LatestCoaches,
    List<HomeMemberDto> TopAthletes,
    List<HomeMemberDto> TopCoaches)
{
    public object ToResponse() => new
    {
        latestMembers = LatestMembers,
        latestAthletes = LatestAthletes,
        latestCoaches = LatestCoaches,
        topAthletes = TopAthletes,
        topCoaches = TopCoaches,
    };
}
