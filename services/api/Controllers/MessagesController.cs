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
public class MessagesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MessagesController(AppDbContext db) => _db = db;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] Guid partnerRequestId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (me.MessagingPageConsentAt is null)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Accept privacy and messaging rules before using chat.", code = "consent_required" });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var req = await _db.PartnerRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == partnerRequestId, ct);
        if (req is null) return NotFound();
        if (req.Status != PartnerRequestStatus.Accepted) return Forbid();
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        var q = _db.ChatMessages.AsNoTracking()
            .Where(m => m.PartnerRequestId == partnerRequestId);

        var total = await q.CountAsync(ct);
        // Newest page first: page 1 = latest messages, returned chronological for the UI.
        var slice = await q
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new { m.Id, m.SenderProfileId, m.Body, m.SentAt, m.IsRead })
            .ToListAsync(ct);
        slice.Reverse();

        return Ok(Paging.Result(slice, total, page, pageSize));
    }

    [HttpPost]
    public async Task<ActionResult<object>> Send([FromBody] SendMessageDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (me.MessagingPageConsentAt is null)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Accept privacy and messaging rules before using chat.", code = "consent_required" });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == dto.PartnerRequestId, ct);
        if (req is null) return NotFound();
        if (req.Status != PartnerRequestStatus.Accepted) return Forbid();
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        var body = (dto.Body ?? "").Trim();
        if (body.Length == 0) return BadRequest(new { message = "Empty message." });

        var msg = new ChatMessage
        {
            Id = Guid.NewGuid(),
            PartnerRequestId = dto.PartnerRequestId,
            SenderProfileId = me.Id,
            Body = body,
            SentAt = DateTimeOffset.UtcNow
        };
        _db.ChatMessages.Add(msg);

        var recipientId = req.FromUserProfileId == me.Id ? req.ToUserProfileId : req.FromUserProfileId;
        var preview = body.Length > 120 ? body[..117] + "…" : body;
        _db.Notifications.Add(NotificationWriter.Create(
            recipientId,
            NotificationKind.Message,
            "Yeni mesaj",
            $"{me.DisplayName}: {preview}",
            "/messages",
            msg.Id));

        await _db.SaveChangesAsync(ct);
        return Ok(new { msg.Id, msg.SenderProfileId, msg.Body, msg.SentAt });
    }
}

public record SendMessageDto(Guid PartnerRequestId, string Body);
