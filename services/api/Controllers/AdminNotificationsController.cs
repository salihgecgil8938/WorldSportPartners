using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;
using WorldSportPartners.Infrastructure.Services;

namespace WorldSportPartners.Api.Controllers;

/// <summary>
/// Admin broadcast notifications — target users (one or many), user type, sport, or location tree.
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
        var explicitIds = new HashSet<Guid>();
        if (dto.UserProfileIds is { Count: > 0 })
        {
            foreach (var id in dto.UserProfileIds)
                explicitIds.Add(id);
        }
        if (dto.UserProfileId.HasValue)
            explicitIds.Add(dto.UserProfileId.Value);

        if (explicitIds.Count > 0)
        {
            return await _db.UserProfiles.AsNoTracking()
                .Where(u => explicitIds.Contains(u.Id) && u.IsActive)
                .Select(u => u.Id)
                .ToListAsync(ct);
        }

        var hasUserType = !string.IsNullOrWhiteSpace(dto.UserType);
        var hasSport = dto.SportId.HasValue;
        var hasLocation = dto.LocationId.HasValue;
        if (!hasUserType && !hasSport && !hasLocation)
            return [];

        var q = _db.UserProfiles.AsNoTracking().Where(u => u.IsActive);

        if (hasUserType)
        {
            switch (dto.UserType!.Trim().ToLowerInvariant())
            {
                case "coach":
                    q = q.Where(u => u.IsCoach && !u.IsAthlete);
                    break;
                case "athlete":
                    q = q.Where(u => u.IsAthlete && !u.IsCoach);
                    break;
                case "both":
                    q = q.Where(u => u.IsCoach && u.IsAthlete);
                    break;
                case "all":
                    // every active profile
                    break;
                default:
                    return [];
            }
        }

        if (hasSport)
        {
            q = q.Where(u => u.SportProfiles.Any(sp => sp.SportId == dto.SportId!.Value));
        }

        if (hasLocation)
        {
            var locationIds = await ExpandLocationTree(dto.LocationId!.Value, ct);
            q = q.Where(u =>
                (u.LocationId != null && locationIds.Contains(u.LocationId.Value))
                || u.Availabilities.Any(a => locationIds.Contains(a.LocationId)));
        }

        return await q.Select(u => u.Id).Distinct().ToListAsync(ct);
    }

    private async Task<List<Guid>> ExpandLocationTree(Guid rootId, CancellationToken ct)
    {
        var cityIds = await _db.Locations.AsNoTracking()
            .Where(l => l.ParentId == rootId && l.Level == 1)
            .Select(l => l.Id)
            .ToListAsync(ct);
        var ids = new List<Guid> { rootId };
        ids.AddRange(cityIds);
        return ids;
    }
}

public record AdminNotificationDto(
    string Title,
    string Body,
    string? Href,
    Guid? UserProfileId,
    List<Guid>? UserProfileIds,
    string? UserType,
    Guid? SportId,
    Guid? LocationId);
