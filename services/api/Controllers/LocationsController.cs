using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LocationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public LocationsController(AppDbContext db) => _db = db;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<object>>> List(
        [FromQuery] Guid? parentId,
        [FromQuery] int? level,
        CancellationToken ct)
    {
        // City-based model: only country (0) and city (1).
        var q = _db.Locations.AsNoTracking().Where(l => l.IsActive && l.Level <= 1);
        if (parentId.HasValue)
            q = q.Where(l => l.ParentId == parentId);
        else if (level.HasValue)
            q = q.Where(l => l.Level == level.Value);
        else
            q = q.Where(l => l.Level == 0);

        var items = await q.OrderBy(l => l.NameEn)
            .Select(l => new { l.Id, l.ParentId, l.Code, l.NameEn, l.NameTr, l.Level, l.IsActive })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<object>> Create([FromBody] LocationCreateDto dto, CancellationToken ct)
    {
        if (dto.Level is < 0 or > 1)
            return BadRequest(new { message = "Only country (0) and city (1) levels are supported." });

        var loc = new Location
        {
            Id = Guid.NewGuid(),
            ParentId = dto.ParentId,
            Code = dto.Code.Trim().ToUpperInvariant(),
            NameEn = dto.NameEn.Trim(),
            NameTr = dto.NameTr.Trim(),
            Level = dto.Level,
            IsActive = true
        };
        _db.Locations.Add(loc);
        await _db.SaveChangesAsync(ct);
        return Ok(new { loc.Id, loc.ParentId, loc.Code, loc.NameEn, loc.NameTr, loc.Level, loc.IsActive });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] LocationUpdateDto dto, CancellationToken ct)
    {
        var loc = await _db.Locations.FindAsync([id], ct);
        if (loc is null) return NotFound();
        loc.NameEn = dto.NameEn.Trim();
        loc.NameTr = dto.NameTr.Trim();
        loc.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record LocationCreateDto(Guid? ParentId, string Code, string NameEn, string NameTr, int Level);
public record LocationUpdateDto(string NameEn, string NameTr, bool IsActive);
