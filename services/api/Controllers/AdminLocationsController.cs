using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/locations")]
public class AdminLocationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminLocationsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] Guid? parentId,
        [FromQuery] int? level,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        // City-based model: country (0) + city (1) only.
        var query = _db.Locations.AsNoTracking().Where(l => l.Level <= 1);

        if (parentId.HasValue)
            query = query.Where(l => l.ParentId == parentId);
        else if (level.HasValue)
            query = query.Where(l => l.Level == level.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(l =>
                l.Code.ToLower().Contains(term) ||
                l.NameEn.ToLower().Contains(term) ||
                l.NameTr.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(l => l.Level).ThenBy(l => l.NameEn)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new { l.Id, l.ParentId, l.Code, l.NameEn, l.NameTr, l.Level, l.IsActive })
            .ToListAsync(ct);

        return Ok(Paging.Result(items, total, page, pageSize));
    }
}
