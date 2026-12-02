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

    /// <summary>
    /// Accepted partnerships for the chat sidebar: unread first, then newest activity.
    /// </summary>
    [HttpGet("conversations")]
    public async Task<ActionResult<object>> Conversations(CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        if (me.MessagingPageConsentAt is null)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Accept privacy and messaging rules before using chat.", code = "consent_required" });

        var accepted = await _db.PartnerRequests.AsNoTracking()
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Include(r => r.Sport)
            .Where(r =>
                r.Status == PartnerRequestStatus.Accepted &&
                (r.FromUserProfileId == me.Id || r.ToUserProfileId == me.Id))
            .ToListAsync(ct);

        if (accepted.Count == 0)
            return Ok(new { items = Array.Empty<object>() });

        var reqIds = accepted.Select(r => r.Id).ToList();

        var lastByReq = await _db.ChatMessages.AsNoTracking()
            .Where(m => reqIds.Contains(m.PartnerRequestId))
            .GroupBy(m => m.PartnerRequestId)
            .Select(g => new
            {
                PartnerRequestId = g.Key,
                LastSentAt = g.Max(m => m.SentAt)
            })
            .ToListAsync(ct);
        var lastAt = lastByReq.ToDictionary(x => x.PartnerRequestId, x => x.LastSentAt);

        // Latest body/sender per thread (join on max SentAt).
        var previewByReq = new Dictionary<Guid, ChatMessage>();
        if (lastAt.Count > 0)
        {
            var lastAts = lastAt.Values.ToList();
            var candidates = await _db.ChatMessages.AsNoTracking()
                .Where(m => reqIds.Contains(m.PartnerRequestId) && lastAts.Contains(m.SentAt))
                .ToListAsync(ct);
            foreach (var m in candidates)
            {
                if (!lastAt.TryGetValue(m.PartnerRequestId, out var expected) || m.SentAt != expected)
                    continue;
                if (!previewByReq.ContainsKey(m.PartnerRequestId))
                    previewByReq[m.PartnerRequestId] = m;
            }
        }

        var unreadByReq = await _db.ChatMessages.AsNoTracking()
            .Where(m =>
                reqIds.Contains(m.PartnerRequestId) &&
                m.SenderProfileId != me.Id &&
                !m.IsRead)
            .GroupBy(m => m.PartnerRequestId)
            .Select(g => new { PartnerRequestId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var unreadMap = unreadByReq.ToDictionary(x => x.PartnerRequestId, x => x.Count);

        var items = accepted.Select(r =>
        {
            var other = r.FromUserProfileId == me.Id ? r.ToUserProfile! : r.FromUserProfile!;
            lastAt.TryGetValue(r.Id, out var last);
            previewByReq.TryGetValue(r.Id, out var lastMsg);
            unreadMap.TryGetValue(r.Id, out var unread);
            var activityAt = last != default ? last : r.RespondedAt ?? r.CreatedAt;
            return new
            {
                PartnerRequestId = r.Id,
                Sport = new { r.Sport!.Id, r.Sport.Name },
                Partner = new
                {
                    other.Id,
                    other.DisplayName,
                    other.OverallRating,
                    other.RatingCount
                },
                UnreadCount = unread,
                LastMessageAt = last != default ? (DateTimeOffset?)last : null,
                LastPreview = lastMsg?.Body,
                LastSenderProfileId = lastMsg?.SenderProfileId,
                ActivityAt = activityAt
            };
        })
        .OrderByDescending(x => x.UnreadCount > 0)
        .ThenByDescending(x => x.ActivityAt)
        .ToList();

        return Ok(new { items });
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

        // Opening the thread marks inbound messages as read.
        await MarkInboundReadAsync(partnerRequestId, me.Id, ct);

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

    /// <summary>Explicit mark-read for a conversation (also runs on List).</summary>
    [HttpPost("read")]
    public async Task<IActionResult> MarkRead([FromBody] MarkReadDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == dto.PartnerRequestId, ct);
        if (req is null) return NotFound();
        if (req.Status != PartnerRequestStatus.Accepted) return Forbid();
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        var updated = await MarkInboundReadAsync(dto.PartnerRequestId, me.Id, ct);
        return Ok(new { updated });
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
            SentAt = DateTimeOffset.UtcNow,
            IsRead = false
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
        return Ok(new { msg.Id, msg.SenderProfileId, msg.Body, msg.SentAt, msg.IsRead });
    }

    private async Task<int> MarkInboundReadAsync(Guid partnerRequestId, Guid myProfileId, CancellationToken ct)
    {
        return await _db.ChatMessages
            .Where(m =>
                m.PartnerRequestId == partnerRequestId &&
                m.SenderProfileId != myProfileId &&
                !m.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true), ct);
    }
}

public record SendMessageDto(Guid PartnerRequestId, string Body);
public record MarkReadDto(Guid PartnerRequestId);
