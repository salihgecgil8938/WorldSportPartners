using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/sports")]
public class AdminSportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly HomeSnapshotCache _homeCache;

    public AdminSportsController(AppDbContext db, HomeSnapshotCache homeCache)
    {
        _db = db;
        _homeCache = homeCache;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = _db.Sports.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.Code.ToLower().Contains(term) ||
                s.Name.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                s.Id,
                s.Code,
                s.Name,
                s.IsActive,
                s.CreatedAt,
                ProfileCount = _db.SportProfiles.Count(sp => sp.SportId == s.Id),
                RequestCount = _db.PartnerRequests.Count(r => r.SportId == s.Id)
            })
            .ToListAsync(ct);

        var items = rows.Select(s =>
        {
            var isProtected = SportRules.IsProtected(s.Id, s.Code);
            return new
            {
                s.Id,
                s.Code,
                s.Name,
                s.IsActive,
                s.CreatedAt,
                s.ProfileCount,
                s.RequestCount,
                IsProtected = isProtected,
                CanDelete = !isProtected && s.ProfileCount == 0 && s.RequestCount == 0
            };
        }).ToList();

        return Ok(Paging.Result(items, total, page, pageSize));
    }

    [HttpPost("{id:guid}/active")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveDto dto, CancellationToken ct)
    {
        var sport = await _db.Sports.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sport is null) return NotFound();

        if (!dto.IsActive && SportRules.IsProtected(sport))
        {
            return Conflict(SportRules.ProtectedPayload(
                "Table tennis cannot be deactivated (search defaults to it)."));
        }

        sport.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateHome();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var sport = await _db.Sports.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sport is null) return NotFound();

        if (SportRules.IsProtected(sport))
        {
            return Conflict(SportRules.ProtectedPayload(
                "Table tennis is the default sport and cannot be deleted."));
        }

        var profileCount = await _db.SportProfiles.CountAsync(sp => sp.SportId == id, ct);
        var requestCount = await _db.PartnerRequests.CountAsync(r => r.SportId == id, ct);
        if (profileCount > 0 || requestCount > 0)
            return Conflict(SportRules.InUsePayload(profileCount, requestCount));

        _db.Sports.Remove(sport);
        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateHome();
        return NoContent();
    }
}
