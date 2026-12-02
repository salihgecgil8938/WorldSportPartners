using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;
using WorldSportPartners.Infrastructure.Services;

namespace WorldSportPartners.Api.Controllers;

/// <summary>
/// Admin broadcast notifications — target a user, sport, or location tree (country/city).
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/notifications")]
public class AdminNotificationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminNotificationsController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<ActionResult<object>> Send([FromBody] AdminNotificationDto dto, CancellationToken ct)
    {
        var title = (dto.Title ?? string.Empty).Trim();
        var body = (dto.Body ?? string.Empty).Trim();
        if (title.Length < 3) return BadRequest(new { message = "Title must be at least 3 characters." });
        if (body.Length < 3) return BadRequest(new { message = "Body must be at least 3 characters." });

        var targets = await ResolveTargetsAsync(dto, ct);
        if (targets.Count == 0)
            return BadRequest(new { message = "No matching users for the selected target." });

        var href = string.IsNullOrWhiteSpace(dto.Href) ? null : dto.Href.Trim();
        foreach (var userId in targets)
        {
            _db.Notifications.Add(NotificationWriter.Create(
                userId,
                NotificationKind.Admin,
                title,
                body,
                href));
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { sent = targets.Count });
    }

    private async Task<List<Guid>> ResolveTargetsAsync(AdminNotificationDto dto, CancellationToken ct)
    {
        if (dto.UserProfileId.HasValue)
        {
            var exists = await _db.UserProfiles.AsNoTracking()
                .AnyAsync(u => u.Id == dto.UserProfileId.Value && u.IsActive, ct);
            return exists ? [dto.UserProfileId.Value] : [];
        }

        var q = _db.UserProfiles.AsNoTracking().Where(u => u.IsActive);

        if (dto.SportId.HasValue)
        {
            q = q.Where(u => u.SportProfiles.Any(sp => sp.SportId == dto.SportId.Value));
        }

        if (dto.LocationId.HasValue)
        {
            var locationIds = await ExpandLocationTree(dto.LocationId.Value, ct);
            q = q.Where(u =>
                (u.LocationId != null && locationIds.Contains(u.LocationId.Value))
                || u.Availabilities.Any(a => locationIds.Contains(a.LocationId)));
        }

        if (!dto.SportId.HasValue && !dto.LocationId.HasValue && !dto.UserProfileId.HasValue)
            return [];

        return await q.Select(u => u.Id).Distinct().ToListAsync(ct);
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
}

public record AdminNotificationDto(
    string Title,
    string Body,
    string? Href,
    Guid? UserProfileId,
    Guid? SportId,
    Guid? LocationId);
