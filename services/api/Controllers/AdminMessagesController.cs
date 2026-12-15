using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

/// <summary>
/// Read-only moderation view of partner chat threads. Does not mark messages read.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/messages")]
public class AdminMessagesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminMessagesController(AppDbContext db) => _db = db;

    /// <summary>
    /// Conversations that have at least one chat message (accepted partnerships).
    /// </summary>
    [HttpGet("conversations")]
    public async Task<ActionResult<object>> Conversations(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        if (pageSize > 100) pageSize = 100;

        var threadIdsWithMessages = _db.ChatMessages.AsNoTracking()
            .Select(m => m.PartnerRequestId)
            .Distinct();

        var query = _db.PartnerRequests.AsNoTracking()
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Include(r => r.Sport)
            .Where(r =>
                r.Status == PartnerRequestStatus.Accepted &&
                threadIdsWithMessages.Contains(r.Id));

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(r =>
                (r.FromUserProfile != null && r.FromUserProfile.DisplayName.ToLower().Contains(term)) ||
                (r.ToUserProfile != null && r.ToUserProfile.DisplayName.ToLower().Contains(term)) ||
                (r.Sport != null && r.Sport.Name.ToLower().Contains(term)));
        }

        var accepted = await query.ToListAsync(ct);
        if (accepted.Count == 0)
        {
            return Ok(new
            {
                items = Array.Empty<object>(),
                total = 0,
                page,
                pageSize,
                totalPages = 0
            });
        }

        var reqIds = accepted.Select(r => r.Id).ToList();

        var aggregates = await _db.ChatMessages.AsNoTracking()
            .Where(m => reqIds.Contains(m.PartnerRequestId))
            .GroupBy(m => m.PartnerRequestId)
            .Select(g => new
            {
                PartnerRequestId = g.Key,
                MessageCount = g.Count(),
                UnreadCount = g.Count(m => !m.IsRead),
                LastSentAt = g.Max(m => m.SentAt)
            })
            .ToListAsync(ct);
        var aggMap = aggregates.ToDictionary(x => x.PartnerRequestId);

        var lastAts = aggregates.Select(a => a.LastSentAt).ToList();
        var lastCandidates = await _db.ChatMessages.AsNoTracking()
            .Where(m => reqIds.Contains(m.PartnerRequestId) && lastAts.Contains(m.SentAt))
            .ToListAsync(ct);
        var previewByReq = new Dictionary<Guid, Domain.Entities.ChatMessage>();
        foreach (var m in lastCandidates)
        {
            if (!aggMap.TryGetValue(m.PartnerRequestId, out var agg) || m.SentAt != agg.LastSentAt)
                continue;
            if (!previewByReq.ContainsKey(m.PartnerRequestId))
                previewByReq[m.PartnerRequestId] = m;
        }

        var ranked = accepted.Select(r =>
            {
                aggMap.TryGetValue(r.Id, out var agg);
                previewByReq.TryGetValue(r.Id, out var lastMsg);
                var activityAt = agg?.LastSentAt ?? r.RespondedAt ?? r.CreatedAt;
                return new
                {
                    PartnerRequestId = r.Id,
                    Status = r.Status.ToString(),
                    Intent = r.Intent.ToString(),
                    Sport = r.Sport is null ? null : new { r.Sport.Id, r.Sport.Name },
                    From = ProfileBrief(r.FromUserProfile),
                    To = ProfileBrief(r.ToUserProfile),
                    MessageCount = agg?.MessageCount ?? 0,
                    UnreadCount = agg?.UnreadCount ?? 0,
                    LastMessageAt = agg?.LastSentAt,
                    LastPreview = lastMsg?.Body,
                    LastSenderProfileId = lastMsg?.SenderProfileId,
                    ActivityAt = activityAt,
                    CreatedAt = r.CreatedAt,
                    RespondedAt = r.RespondedAt
                };
            })
            .OrderByDescending(x => x.ActivityAt)
            .ToList();

        var total = ranked.Count;
        var items = ranked
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Ok(new
        {
            items,
            total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    [HttpGet]
    public async Task<ActionResult<object>> Thread(
        [FromQuery] Guid partnerRequestId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        if (pageSize > 200) pageSize = 200;

        var req = await _db.PartnerRequests.AsNoTracking()
            .Include(r => r.FromUserProfile)
            .Include(r => r.ToUserProfile)
            .Include(r => r.Sport)
            .FirstOrDefaultAsync(r => r.Id == partnerRequestId, ct);
        if (req is null) return NotFound();

        var q = _db.ChatMessages.AsNoTracking()
            .Where(m => m.PartnerRequestId == partnerRequestId);

        var total = await q.CountAsync(ct);
        var slice = await q
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new
            {
                m.Id,
                m.SenderProfileId,
                SenderName = m.SenderProfile != null ? m.SenderProfile.DisplayName : "",
                SenderIsBot = m.SenderProfile != null && m.SenderProfile.IsBot,
                m.Body,
                m.SentAt,
                m.IsRead
            })
            .ToListAsync(ct);
        slice.Reverse();

        return Ok(new
        {
            conversation = new
            {
                PartnerRequestId = req.Id,
                Status = req.Status.ToString(),
                Intent = req.Intent.ToString(),
                Sport = req.Sport is null ? null : new { req.Sport.Id, req.Sport.Name },
                From = ProfileBrief(req.FromUserProfile),
                To = ProfileBrief(req.ToUserProfile),
                RequestMessage = req.Message,
                CreatedAt = req.CreatedAt,
                RespondedAt = req.RespondedAt
            },
            items = slice,
            total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    private static object? ProfileBrief(Domain.Entities.UserProfile? p)
    {
        if (p is null) return null;
        return new
        {
            p.Id,
            p.DisplayName,
            p.IsBot,
            p.IsActive,
            p.IsAthlete,
            p.IsCoach
        };
    }
}
