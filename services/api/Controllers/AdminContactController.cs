using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/contact")]
public class AdminContactController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminContactController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] string? kind,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = _db.ContactInquiries.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            switch (status.Trim().ToLowerInvariant())
            {
                case "unread":
                    query = query.Where(x => x.ReadAt == null);
                    break;
                case "read":
                    query = query.Where(x => x.ReadAt != null);
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(kind) &&
            Enum.TryParse<Domain.Enums.ContactInquiryKind>(kind, ignoreCase: true, out var kindFilter))
        {
            query = query.Where(x => x.Kind == kindFilter);
        }

        var total = await query.CountAsync(ct);
        var unread = await _db.ContactInquiries.AsNoTracking().CountAsync(x => x.ReadAt == null, ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                kind = x.Kind.ToString(),
                x.FullName,
                x.Email,
                x.Phone,
                x.Subject,
                x.Message,
                x.UserProfileId,
                x.CreatedAt,
                x.ReadAt,
                isRead = x.ReadAt != null
            })
            .ToListAsync(ct);

        return Ok(new
        {
            items,
            total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(total / (double)pageSize),
            unread
        });
    }

    [HttpPost("mark-read")]
    public async Task<ActionResult<object>> MarkRead([FromBody] MarkContactReadDto dto, CancellationToken ct)
    {
        if (dto.Ids is null || dto.Ids.Count == 0)
            return BadRequest(new { message = "Select at least one inquiry." });

        var now = DateTimeOffset.UtcNow;
        var updated = await _db.ContactInquiries
            .Where(x => dto.Ids.Contains(x.Id) && x.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ReadAt, now), ct);

        return Ok(new { updated });
    }

    [HttpPost("mark-all-read")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var updated = await _db.ContactInquiries
            .Where(x => x.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ReadAt, now), ct);
        return Ok(new { updated });
    }
}

public record MarkContactReadDto(List<Guid> Ids);
