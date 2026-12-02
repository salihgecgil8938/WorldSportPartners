using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;
using WorldSportPartners.Infrastructure.Services;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PartnersController : ControllerBase
{
    private readonly AppDbContext _db;

    public PartnersController(AppDbContext db) => _db = db;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    /// <summary>
    /// Search partners by sport / location / level with optional soft date window.
    /// Location is the primary hard filter when set. Date is soft: prefer overlapping
    /// availability, keep nearby players when the window is sparse, never dump distant noise.
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<object>> Search(
        [FromQuery] Guid sportId,
        [FromQuery] Guid? locationId,
        [FromQuery] string? level,
        [FromQuery] DateOnly? date,
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        // Soft window: dateFrom/dateTo preferred; legacy single `date` still works.
        DateOnly? windowFrom = dateFrom ?? date;
        DateOnly? windowTo = dateTo ?? date;
        if (windowFrom.HasValue && windowTo.HasValue && windowTo < windowFrom)
            (windowFrom, windowTo) = (windowTo, windowFrom);
        var dateMatters = windowFrom.HasValue && windowTo.HasValue;

        List<Guid>? locationIds = null;
        Guid? selectedCountryId = null;
        if (locationId.HasValue)
        {
            locationIds = await ExpandLocationTree(locationId.Value, ct);
            selectedCountryId = await ResolveCountryId(locationId.Value, ct);
        }

        // Profiles with availability overlapping the soft window (optionally at location).
        HashSet<Guid> dateMatchIds = new();
        if (dateMatters)
        {
            var availQ = _db.UserLocationAvailabilities.AsNoTracking()
                .Where(a => a.FromDate <= windowTo!.Value && a.ToDate >= windowFrom!.Value);
            if (locationIds is not null)
                availQ = availQ.Where(a => locationIds.Contains(a.LocationId));
            dateMatchIds = (await availQ.Select(a => a.UserProfileId).Distinct().ToListAsync(ct)).ToHashSet();
        }

        HashSet<Guid>? locationPresenceIds = null;
        if (locationIds is not null)
        {
            locationPresenceIds = (await _db.UserLocationAvailabilities.AsNoTracking()
                .Where(a => locationIds.Contains(a.LocationId))
                .Select(a => a.UserProfileId)
                .Distinct()
                .ToListAsync(ct)).ToHashSet();
        }

        var q = _db.SportProfiles.AsNoTracking()
            .Include(sp => sp.UserProfile)!.ThenInclude(u => u!.Location)
            .Include(sp => sp.Sport)
            .Where(sp => sp.SportId == sportId
                && sp.UserProfileId != me.Id
                && sp.UserProfile!.IsActive
                && !sp.UserProfile.IsAdmin);

        if (!string.IsNullOrWhiteSpace(level))
            q = q.Where(sp => sp.Level == level);

        // Location-first hard scope: home location in tree OR availability at location.
        if (locationIds is not null)
        {
            var presence = locationPresenceIds ?? new HashSet<Guid>();
            q = q.Where(sp =>
                (sp.UserProfile!.LocationId != null && locationIds.Contains(sp.UserProfile.LocationId.Value))
                || presence.Contains(sp.UserProfileId));
        }

        var candidates = await q.Select(sp => new
        {
            ProfileId = sp.UserProfileId,
            sp.UserProfile!.DisplayName,
            LocationId = sp.UserProfile.LocationId,
            Location = sp.UserProfile.Location == null ? null : new
            {
                sp.UserProfile.Location.Id,
                sp.UserProfile.Location.ParentId,
                sp.UserProfile.Location.NameEn,
                sp.UserProfile.Location.NameTr,
                sp.UserProfile.Location.Code,
                sp.UserProfile.Location.Level
            },
            PreferredVenue = sp.UserProfile.PreferredVenue,
            AboutText = sp.UserProfile.AboutText,
            SportId = sp.SportId,
            SportName = sp.Sport!.Name,
            sp.Level,
            sp.Club,
            sp.Availability,
            Ratings = new
            {
                sp.UserProfile.OverallRating,
                sp.UserProfile.RatingCount,
                sp.UserProfile.AvgReliability,
                sp.UserProfile.AvgSkillMatch,
                sp.UserProfile.AvgSportsmanship,
                sp.UserProfile.AvgCommunication
            }
        }).ToListAsync(ct);

        var dateMatchCount = candidates.Count(c => dateMatchIds.Contains(c.ProfileId));
        // Soft empty window: keep location cohort instead of zeroing out.
        var relaxedDate = dateMatters && dateMatchCount == 0 && locationIds is not null;

        var presenceSet = locationPresenceIds ?? new HashSet<Guid>();
        var ranked = candidates
            .Select(c =>
            {
                var inTree = locationIds is not null
                    && c.LocationId.HasValue
                    && locationIds.Contains(c.LocationId.Value);
                var hasPresence = presenceSet.Contains(c.ProfileId);
                var sameCountry = false;
                if (selectedCountryId.HasValue && c.Location is not null)
                {
                    sameCountry = c.Location.Level == 0
                        ? c.Location.Id == selectedCountryId.Value
                        : c.Location.ParentId == selectedCountryId.Value
                          || c.Location.Id == selectedCountryId.Value;
                }

                var dateHit = dateMatters && dateMatchIds.Contains(c.ProfileId);
                // Lower is better: date+local → local → same country → distant.
                var rank = dateHit && (inTree || hasPresence) ? 0
                    : (inTree || hasPresence) ? (dateMatters ? 1 : 0)
                    : sameCountry ? 2
                    : 3;

                return new { Row = c, Rank = rank, DateHit = dateHit };
            })
            // Location-first: drop distant noise when a place is selected.
            .Where(x => locationIds is null || x.Rank <= 1)
            // One row per user (keep best rank / date hit / rating).
            .GroupBy(x => x.Row.ProfileId)
            .Select(g => g
                .OrderBy(x => x.Rank)
                .ThenByDescending(x => x.DateHit)
                .ThenByDescending(x => x.Row.Ratings.OverallRating)
                .ThenByDescending(x => x.Row.Ratings.RatingCount)
                .First())
            .OrderBy(x => x.Rank)
            .ThenByDescending(x => x.DateHit)
            .ThenByDescending(x => x.Row.Ratings.OverallRating)
            .ThenByDescending(x => x.Row.Ratings.RatingCount)
            .ToList();

        var total = ranked.Count;
        var pageRows = ranked.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var profileIds = pageRows.Select(r => r.Row.ProfileId).ToList();

        var pending = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.FromUserProfileId == me.Id &&
                r.SportId == sportId &&
                r.Status == PartnerRequestStatus.Pending &&
                profileIds.Contains(r.ToUserProfileId))
            .Select(r => new { r.Id, r.ToUserProfileId, r.CreatedAt })
            .ToListAsync(ct);
        // One pending marker per target (latest wins if legacy duplicates exist).
        var pendingByTarget = pending
            .GroupBy(x => x.ToUserProfileId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First().Id);

        // Availability windows for chips (look ahead from window start or today).
        var chipFrom = windowFrom ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var chipTo = windowTo ?? chipFrom.AddDays(14);
        if (chipTo < chipFrom.AddDays(14))
            chipTo = chipFrom.AddDays(14);

        var availRows = profileIds.Count == 0
            ? new List<UserLocationAvailability>()
            : await _db.UserLocationAvailabilities.AsNoTracking()
                .Include(a => a.Location)
                .Where(a => profileIds.Contains(a.UserProfileId)
                    && a.FromDate <= chipTo
                    && a.ToDate >= chipFrom)
                .OrderBy(a => a.FromDate)
                .ToListAsync(ct);
        var availByProfile = availRows
            .GroupBy(a => a.UserProfileId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var results = pageRows.Select(x =>
        {
            var r = x.Row;
            availByProfile.TryGetValue(r.ProfileId, out var windows);
            windows ??= new List<UserLocationAvailability>();
            var days = ExpandAvailabilityDays(windows, chipFrom, chipTo, maxDays: 10);
            return new
            {
                r.ProfileId,
                r.DisplayName,
                Location = r.Location is null ? null : new
                {
                    r.Location.Id,
                    r.Location.NameEn,
                    r.Location.NameTr,
                    r.Location.Code,
                    r.Location.Level
                },
                r.PreferredVenue,
                r.AboutText,
                r.SportId,
                r.SportName,
                r.Level,
                r.Club,
                r.Availability,
                r.Ratings,
                MatchedDate = x.DateHit,
                AvailabilityDays = days,
                AvailabilityWindows = windows.Select(a => new
                {
                    a.FromDate,
                    a.ToDate,
                    a.VenueName,
                    Location = a.Location is null ? null : new
                    {
                        a.Location.Id,
                        a.Location.NameEn,
                        a.Location.NameTr,
                        a.Location.Code
                    }
                }),
                PendingRequestId = pendingByTarget.TryGetValue(r.ProfileId, out var reqId) ? (Guid?)reqId : null,
                RequestSent = pendingByTarget.ContainsKey(r.ProfileId)
            };
        }).ToList();

        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        return Ok(new
        {
            items = results,
            total,
            page,
            pageSize,
            totalPages,
            dateMatters,
            relaxedDate,
            dateMatchCount,
            window = dateMatters ? new { from = windowFrom, to = windowTo } : null
        });
    }

    private static List<string> ExpandAvailabilityDays(
        IEnumerable<UserLocationAvailability> windows,
        DateOnly from,
        DateOnly to,
        int maxDays)
    {
        var days = new List<string>();
        foreach (var w in windows.OrderBy(a => a.FromDate))
        {
            var start = w.FromDate < from ? from : w.FromDate;
            var end = w.ToDate > to ? to : w.ToDate;
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                var iso = d.ToString("yyyy-MM-dd");
                if (days.Contains(iso)) continue;
                days.Add(iso);
                if (days.Count >= maxDays) return days;
            }
        }
        return days;
    }

    private async Task<Guid?> ResolveCountryId(Guid locationId, CancellationToken ct)
    {
        var loc = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == locationId, ct);
        if (loc is null) return null;
        if (loc.Level == 0) return loc.Id;
        if (loc.Level == 1) return loc.ParentId;
        if (loc.Level == 2 && loc.ParentId.HasValue)
        {
            var city = await _db.Locations.AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == loc.ParentId.Value, ct);
            return city?.ParentId;
        }
        return null;
    }

    private async Task<List<Guid>> ExpandLocationTree(Guid rootId, CancellationToken ct)
    {
        var cityIds = await _db.Locations.AsNoTracking()
            .Where(l => l.ParentId == rootId)
            .Select(l => l.Id)
            .ToListAsync(ct);
        var districtIds = cityIds.Count == 0
            ? new List<Guid>()
            : await _db.Locations.AsNoTracking()
                .Where(l => l.ParentId != null && cityIds.Contains(l.ParentId.Value))
                .Select(l => l.Id)
                .ToListAsync(ct);
        var ids = new List<Guid> { rootId };
        ids.AddRange(cityIds);
        ids.AddRange(districtIds);
        return ids;
    }

    [HttpGet("requests")]
    public async Task<ActionResult<object>> MyRequests(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? status = null,
        [FromQuery] string? direction = null,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var q = _db.PartnerRequests.AsNoTracking()
            .Include(r => r.Sport)
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Where(r => r.FromUserProfileId == me.Id || r.ToUserProfileId == me.Id);

        if (string.Equals(direction, "incoming", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.ToUserProfileId == me.Id);
        else if (string.Equals(direction, "outgoing", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.FromUserProfileId == me.Id);

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<PartnerRequestStatus>(status, ignoreCase: true, out var statusFilter))
        {
            q = q.Where(r => r.Status == statusFilter);
        }

        // One row per counterpart user (+ sport): keep the most recent request only.
        var latest = await q
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var deduped = latest
            .GroupBy(r =>
            {
                var otherId = r.FromUserProfileId == me.Id ? r.ToUserProfileId : r.FromUserProfileId;
                return (OtherId: otherId, r.SportId);
            })
            .Select(g => g.First()) // already ordered by CreatedAt desc
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

        var total = deduped.Count;
        var pageItems = deduped
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.Message,
                r.CreatedAt,
                r.RespondedAt,
                Sport = new { r.Sport!.Id, r.Sport.Name },
                From = new
                {
                    r.FromUserProfile!.Id,
                    r.FromUserProfile.DisplayName,
                    r.FromUserProfile.OverallRating,
                    r.FromUserProfile.RatingCount
                },
                To = new
                {
                    r.ToUserProfile!.Id,
                    r.ToUserProfile.DisplayName,
                    r.ToUserProfile.OverallRating,
                    r.ToUserProfile.RatingCount
                },
                Direction = r.FromUserProfileId == me.Id ? "outgoing" : "incoming"
            })
            .ToList();

        return Ok(Paging.Result(pageItems, total, page, pageSize));
    }

    [HttpPost("requests")]
    public async Task<ActionResult<object>> CreateRequest([FromBody] PartnerRequestCreateDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (dto.ToUserProfileId == me.Id) return BadRequest(new { message = "Cannot request yourself." });

        var existing = await _db.PartnerRequests
            .Where(r =>
                r.FromUserProfileId == me.Id &&
                r.ToUserProfileId == dto.ToUserProfileId &&
                r.SportId == dto.SportId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        if (existing.Any(r => r.Status == PartnerRequestStatus.Pending))
            return Conflict(new { message = "Pending request already exists." });
        if (existing.Any(r => r.Status == PartnerRequestStatus.Accepted))
            return Conflict(new { message = "You are already partners." });

        // Reuse the latest cancelled/rejected row instead of stacking duplicates.
        var reusable = existing.FirstOrDefault(r =>
            r.Status is PartnerRequestStatus.Cancelled or PartnerRequestStatus.Rejected);
        PartnerRequest req;
        if (reusable is not null)
        {
            reusable.Status = PartnerRequestStatus.Pending;
            reusable.Message = dto.Message;
            reusable.CreatedAt = DateTimeOffset.UtcNow;
            reusable.RespondedAt = null;
            req = reusable;
        }
        else
        {
            req = new PartnerRequest
            {
                Id = Guid.NewGuid(),
                FromUserProfileId = me.Id,
                ToUserProfileId = dto.ToUserProfileId,
                SportId = dto.SportId,
                Message = dto.Message,
                Status = PartnerRequestStatus.Pending,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.PartnerRequests.Add(req);
        }

        _db.Notifications.Add(NotificationWriter.Create(
            dto.ToUserProfileId,
            NotificationKind.PartnerRequest,
            "Yeni partner isteği",
            $"{me.DisplayName} sana partner isteği gönderdi.",
            "/requests",
            req.Id));
        await _db.SaveChangesAsync(ct);
        return Ok(new { req.Id, req.Status });
    }

    [HttpPost("requests/{id:guid}/respond")]
    public async Task<IActionResult> Respond(Guid id, [FromBody] PartnerRespondDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (req is null) return NotFound();
        if (req.ToUserProfileId != me.Id) return Forbid();
        if (req.Status != PartnerRequestStatus.Pending) return BadRequest(new { message = "Not pending." });

        req.Status = dto.Accept ? PartnerRequestStatus.Accepted : PartnerRequestStatus.Rejected;
        req.RespondedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(new { req.Id, req.Status });
    }

    /// <summary>Sender withdraws a pending partner request.</summary>
    [HttpPost("requests/{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (req is null) return NotFound();
        if (req.FromUserProfileId != me.Id) return Forbid();
        if (req.Status != PartnerRequestStatus.Pending) return BadRequest(new { message = "Only pending requests can be withdrawn." });

        req.Status = PartnerRequestStatus.Cancelled;
        req.RespondedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(new { req.Id, req.Status });
    }
}

public record PartnerRequestCreateDto(Guid ToUserProfileId, Guid SportId, string? Message);
public record PartnerRespondDto(bool Accept);
