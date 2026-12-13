using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

    public FeedController(AppDbContext db) => _db = db;

    /// <summary>
    /// Newest partner-seeking activity first (outgoing partner requests).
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

        var feed = requestRows.Select(r => new RecentSeekerDto(
            r.Id,
            "request",
            r.ProfileId,
            r.DisplayName,
            r.SportName ?? "Table Tennis",
            null,
            r.PreferredVenue,
            null, // do not publish private request notes
            r.LocId is null ? null : new FeedLocationDto(r.LocId.Value, r.LocNameEn!, r.LocNameTr!, r.LocCode!, r.LocLevel ?? 0),
            r.CreatedAt,
            r.OverallRating,
            r.RatingCount)).ToList();

        // One row per user — keep the newest activity only.
        var unique = feed
            .OrderByDescending(x => x.CreatedAt)
            .DistinctBy(x => x.ProfileId)
            .Take(take)
            .ToList();

        return Ok(unique);
    }

    /// <summary>
    /// Home highlights: latest athletes/coaches and top-rated athletes/coaches (default take=5).
    /// </summary>
    [HttpGet("highlights")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Highlights(
        [FromQuery] int take = 5,
        CancellationToken ct = default)
    {
        if (take < 1) take = 5;
        if (take > 20) take = 20;

        var baseQuery = _db.UserProfiles.AsNoTracking()
            .Where(u => u.IsActive && !u.IsAdmin && u.DeletedAt == null);

        var latestAthletes = await ProjectMembers(
            baseQuery.Where(u => u.IsAthlete)
                .OrderByDescending(u => u.CreatedAt)
                .Take(take),
            ct);

        var latestCoaches = await ProjectMembers(
            baseQuery.Where(u => u.IsCoach)
                .OrderByDescending(u => u.CreatedAt)
                .Take(take),
            ct);

        var topAthletes = await ProjectMembers(
            baseQuery.Where(u => u.IsAthlete && u.RatingCount > 0)
                .OrderByDescending(u => u.OverallRating)
                .ThenByDescending(u => u.RatingCount)
                .ThenBy(u => u.DisplayName)
                .Take(take),
            ct);

        var topCoaches = await ProjectMembers(
            baseQuery.Where(u => u.IsCoach && u.RatingCount > 0)
                .OrderByDescending(u => u.OverallRating)
                .ThenByDescending(u => u.RatingCount)
                .ThenBy(u => u.DisplayName)
                .Take(take),
            ct);

        return Ok(new
        {
            latestAthletes,
            latestCoaches,
            topAthletes,
            topCoaches,
        });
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
                    .Select(sp => sp.Sport!.Name)
                    .FirstOrDefault(),
                u.SportProfiles
                    .Select(sp => sp.Level)
                    .FirstOrDefault()))
            .ToListAsync(ct);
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
    string? Note,
    FeedLocationDto? Location,
    DateTimeOffset CreatedAt,
    double OverallRating,
    int RatingCount);
