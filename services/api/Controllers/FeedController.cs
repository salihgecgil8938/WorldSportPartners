using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

/// <summary>
/// Public activity feed — recent athletes looking for a table-tennis partner.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FeedController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly HomeSnapshotCache _homeCache;

    public FeedController(AppDbContext db, HomeSnapshotCache homeCache)
    {
        _db = db;
        _homeCache = homeCache;
    }

    /// <summary>
    /// Newest partner-seeking activity first: location availabilities + outgoing partner requests.
    /// At most one entry per user (the most recent activity).
    /// </summary>
    [HttpGet("recent-seekers")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<RecentSeekerDto>>> RecentSeekers(
        [FromQuery] int take = 12,
        CancellationToken ct = default)
    {
        if (take < 1) take = 12;
        if (take > 40) take = 40;

        // Pull extra rows so per-user dedupe still fills the page.
        var candidateTake = Math.Clamp(take * 6, take, 120);

        var availRows = await _db.UserLocationAvailabilities.AsNoTracking()
            .Where(a => a.UserProfile!.IsActive && !a.UserProfile.IsAdmin)
            .OrderByDescending(a => a.CreatedAt)
            .Take(candidateTake)
            .Select(a => new
            {
                a.Id,
                a.UserProfileId,
                DisplayName = a.UserProfile!.DisplayName,
                a.VenueName,
                PreferredVenue = a.UserProfile.PreferredVenue,
                a.FromDate,
                a.ToDate,
                a.Note,
                a.CreatedAt,
                OverallRating = a.UserProfile.OverallRating,
                RatingCount = a.UserProfile.RatingCount,
                LocId = a.Location!.Id,
                LocNameEn = a.Location.NameEn,
                LocNameTr = a.Location.NameTr,
                LocCode = a.Location.Code,
                LocLevel = a.Location.Level,
                SportName = a.UserProfile.SportProfiles
                    .Select(sp => sp.Sport!.Name)
                    .FirstOrDefault(),
                Level = a.UserProfile.SportProfiles
                    .Select(sp => sp.Level)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        // Public feed: never expose private partner-request messages (phone/WhatsApp/etc.).
        var requestRows = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.Status == PartnerRequestStatus.Pending &&
                r.FromUserProfile!.IsActive &&
                !r.FromUserProfile.IsAdmin)
            .OrderByDescending(r => r.CreatedAt)
            .Take(candidateTake)
            .Select(r => new
            {
                r.Id,
                ProfileId = r.FromUserProfileId,
                DisplayName = r.FromUserProfile!.DisplayName,
                PreferredVenue = r.FromUserProfile.PreferredVenue,
                r.CreatedAt,
                OverallRating = r.FromUserProfile.OverallRating,
                RatingCount = r.FromUserProfile.RatingCount,
                SportName = r.Sport!.Name,
                LocId = r.FromUserProfile.Location != null ? (Guid?)r.FromUserProfile.Location.Id : null,
                LocNameEn = r.FromUserProfile.Location != null ? r.FromUserProfile.Location.NameEn : null,
                LocNameTr = r.FromUserProfile.Location != null ? r.FromUserProfile.Location.NameTr : null,
                LocCode = r.FromUserProfile.Location != null ? r.FromUserProfile.Location.Code : null,
                LocLevel = r.FromUserProfile.Location != null ? (int?)r.FromUserProfile.Location.Level : null
            })
            .ToListAsync(ct);

        var feed = new List<RecentSeekerDto>(availRows.Count + requestRows.Count);

        foreach (var a in availRows)
        {
            feed.Add(new RecentSeekerDto(
                a.Id,
                "availability",
                a.UserProfileId,
                a.DisplayName,
                a.SportName ?? "Table Tennis",
                a.Level,
                a.VenueName ?? a.PreferredVenue,
                a.FromDate,
                a.ToDate,
                a.Note,
                a.LocId == default ? null : new FeedLocationDto(a.LocId, a.LocNameEn, a.LocNameTr, a.LocCode, a.LocLevel),
                a.CreatedAt,
                a.OverallRating,
                a.RatingCount));
        }

        foreach (var r in requestRows)
        {
            feed.Add(new RecentSeekerDto(
                r.Id,
                "request",
                r.ProfileId,
                r.DisplayName,
                r.SportName ?? "Table Tennis",
                null,
                r.PreferredVenue,
                null,
                null,
                null, // do not publish private request notes
                r.LocId is null ? null : new FeedLocationDto(r.LocId.Value, r.LocNameEn!, r.LocNameTr!, r.LocCode!, r.LocLevel ?? 0),
                r.CreatedAt,
                r.OverallRating,
                r.RatingCount));
        }

        // One row per user — keep the newest activity only.
        var unique = feed
            .OrderByDescending(x => x.CreatedAt)
            .DistinctBy(x => x.ProfileId)
            .Take(take)
            .ToList();

        return Ok(unique);
    }

    /// <summary>
    /// Home highlights: latest members (up to 25) plus compact athlete/coach boards.
    /// Served from memory cache; rebuilds when member counts change.
    /// </summary>
    [HttpGet("highlights")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Highlights(
        [FromQuery] int take = 25,
        CancellationToken ct = default)
    {
        return Ok(await _homeCache.GetHighlightsAsync(take, ct));
    }
}

public record FeedLocationDto(Guid Id, string NameEn, string NameTr, string Code, int Level);

public record HomeMemberDto(
    Guid Id,
    string DisplayName,
    bool IsAthlete,
    bool IsCoach,
    double OverallRating,
    int RatingCount,
    decimal? CoachHourlyRate,
    string? CoachHourlyCurrency,
    DateTimeOffset CreatedAt,
    FeedLocationDto? Location,
    Guid? SportId,
    string? SportName,
    string? Level);

public record RecentSeekerDto(
    Guid Id,
    string Kind,
    Guid ProfileId,
    string DisplayName,
    string SportName,
    string? Level,
    string? PreferredVenue,
    DateOnly? FromDate,
    DateOnly? ToDate,
    string? Note,
    FeedLocationDto? Location,
    DateTimeOffset CreatedAt,
    double OverallRating,
    int RatingCount);
