using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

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

    /// <summary>Search partner candidates by sport / location / level.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<object>>> Search(
        [FromQuery] Guid sportId,
        [FromQuery] Guid? locationId,
        [FromQuery] string? level,
        CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var q = _db.SportProfiles.AsNoTracking()
            .Include(sp => sp.UserProfile)!.ThenInclude(u => u!.Location)
            .Include(sp => sp.Sport)
            .Where(sp => sp.SportId == sportId && sp.UserProfileId != me.Id && sp.UserProfile!.IsActive);

        if (locationId.HasValue)
        {
            // Match exact location or any descendant (country → city → district).
            var rootId = locationId.Value;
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
            var locationIds = new List<Guid> { rootId };
            locationIds.AddRange(cityIds);
            locationIds.AddRange(districtIds);
            q = q.Where(sp => sp.UserProfile!.LocationId != null && locationIds.Contains(sp.UserProfile.LocationId.Value));
        }

        if (!string.IsNullOrWhiteSpace(level))
            q = q.Where(sp => sp.Level == level);

        var results = await q.Take(50).Select(sp => new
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
            SportId = sp.SportId,
            SportName = sp.Sport!.Name,
            sp.Level,
            sp.Club,
            sp.Availability
        }).ToListAsync(ct);

        return Ok(results);
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IEnumerable<object>>> MyRequests(CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var items = await _db.PartnerRequests.AsNoTracking()
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Include(r => r.Sport)
            .Where(r => r.FromUserProfileId == me.Id || r.ToUserProfileId == me.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.Message,
                r.CreatedAt,
                r.RespondedAt,
                Sport = new { r.Sport!.Id, r.Sport.Name },
                From = new { r.FromUserProfile!.Id, r.FromUserProfile.DisplayName },
                To = new { r.ToUserProfile!.Id, r.ToUserProfile.DisplayName },
                Direction = r.FromUserProfileId == me.Id ? "outgoing" : "incoming"
            })
            .ToListAsync(ct);

        return Ok(items);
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
}

public record PartnerRequestCreateDto(Guid ToUserProfileId, Guid SportId, string? Message);
public record PartnerRespondDto(bool Accept);
