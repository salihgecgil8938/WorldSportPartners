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
    /// Search partners by sport / location tree / level / optional presence date.
    /// Date matches users whose availability window covers that day at the location (or primary location fallback).
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<object>> Search(
        [FromQuery] Guid sportId,
        [FromQuery] Guid? locationId,
        [FromQuery] string? level,
        [FromQuery] DateOnly? date,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        List<Guid>? locationIds = null;
        if (locationId.HasValue)
            locationIds = await ExpandLocationTree(locationId.Value, ct);

        List<Guid>? availableProfileIds = null;
        if (date.HasValue || locationIds is not null)
        {
            var availQ = _db.UserLocationAvailabilities.AsNoTracking().AsQueryable();
            if (date.HasValue)
                availQ = availQ.Where(a => a.FromDate <= date.Value && a.ToDate >= date.Value);
            if (locationIds is not null)
                availQ = availQ.Where(a => locationIds.Contains(a.LocationId));

            availableProfileIds = await availQ.Select(a => a.UserProfileId).Distinct().ToListAsync(ct);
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

        if (date.HasValue)
        {
            // Date-scoped search: only presence windows covering that day.
            var ids = availableProfileIds ?? new List<Guid>();
            q = q.Where(sp => ids.Contains(sp.UserProfileId));
        }
        else if (locationIds is not null)
        {
            var ids = availableProfileIds ?? new List<Guid>();
            q = q.Where(sp =>
                ids.Contains(sp.UserProfileId)
                || (sp.UserProfile!.LocationId != null && locationIds.Contains(sp.UserProfile.LocationId.Value)));
        }

        var ordered = q
            .OrderByDescending(sp => sp.UserProfile!.OverallRating)
            .ThenByDescending(sp => sp.UserProfile!.RatingCount);

        var total = await ordered.CountAsync(ct);
        var rows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(sp => new
            {
                ProfileId = sp.UserProfileId,
                sp.UserProfile!.DisplayName,
                Location = sp.UserProfile.Location == null ? null : new
                {
                    sp.UserProfile.Location.Id,
                    sp.UserProfile.Location.NameEn,
                    sp.UserProfile.Location.NameTr,
                    sp.UserProfile.Location.Code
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

        var profileIds = rows.Select(r => r.ProfileId).ToList();
        var pending = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.FromUserProfileId == me.Id &&
                r.SportId == sportId &&
                r.Status == PartnerRequestStatus.Pending &&
                profileIds.Contains(r.ToUserProfileId))
            .Select(r => new { r.Id, r.ToUserProfileId })
            .ToListAsync(ct);
        var pendingByTarget = pending.ToDictionary(x => x.ToUserProfileId, x => x.Id);

        var results = rows.Select(r => new
        {
            r.ProfileId,
            r.DisplayName,
            r.Location,
            r.PreferredVenue,
            r.AboutText,
            r.SportId,
            r.SportName,
            r.Level,
            r.Club,
            r.Availability,
            r.Ratings,
            PendingRequestId = pendingByTarget.TryGetValue(r.ProfileId, out var reqId) ? (Guid?)reqId : null,
            RequestSent = pendingByTarget.ContainsKey(r.ProfileId)
        }).ToList();

        return Ok(Paging.Result(results, total, page, pageSize));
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

        var ordered = q.OrderByDescending(r => r.CreatedAt);
        var total = await ordered.CountAsync(ct);
        var items = await ordered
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
            .ToListAsync(ct);

        return Ok(Paging.Result(items, total, page, pageSize));
    }

    [HttpPost("requests")]
    public async Task<ActionResult<object>> CreateRequest([FromBody] PartnerRequestCreateDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (dto.ToUserProfileId == me.Id) return BadRequest(new { message = "Cannot request yourself." });

        var exists = await _db.PartnerRequests.AnyAsync(r =>
            r.FromUserProfileId == me.Id &&
            r.ToUserProfileId == dto.ToUserProfileId &&
            r.SportId == dto.SportId &&
            r.Status == PartnerRequestStatus.Pending, ct);
        if (exists) return Conflict(new { message = "Pending request already exists." });

        var req = new PartnerRequest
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
