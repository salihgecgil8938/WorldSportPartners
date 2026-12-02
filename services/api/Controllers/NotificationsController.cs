using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public NotificationsController(AppDbContext db) => _db = db;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount(CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return Ok(new { count = 0 });

        var count = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserProfileId == me.Id && !n.IsRead, ct);
        return Ok(new { count });
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var q = _db.Notifications.AsNoTracking()
            .Where(n => n.UserProfileId == me.Id);
        if (unreadOnly) q = q.Where(n => !n.IsRead);

        var ordered = q.OrderByDescending(n => n.CreatedAt);
        var total = await ordered.CountAsync(ct);
        var unread = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserProfileId == me.Id && !n.IsRead, ct);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new
            {
                n.Id,
                n.Kind,
                n.Title,
                n.Body,
                n.Href,
                n.RelatedEntityId,
                n.IsRead,
                n.ReadAt,
                n.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(new
        {
            items,
            total,
            page,
            pageSize,
            totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize),
            unreadCount = unread
        });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserProfileId == me.Id, ct);
        if (n is null) return NotFound();
        if (!n.IsRead)
        {
            n.IsRead = true;
            n.ReadAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
        return Ok(new { n.Id, n.IsRead, n.ReadAt });
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var now = DateTimeOffset.UtcNow;
        var updated = await _db.Notifications
            .Where(n => n.UserProfileId == me.Id && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, now), ct);

        return Ok(new { updated });
    }
}
