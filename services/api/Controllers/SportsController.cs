using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SportsController(AppDbContext db) => _db = db;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<object>>> GetActive(CancellationToken ct)
    {
        var sports = await _db.Sports.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Code, s.Name, s.IsActive })
            .ToListAsync(ct);
        return Ok(sports);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<object>> Create([FromBody] SportCreateDto dto, CancellationToken ct)
    {
        var code = dto.Code.Trim().ToLowerInvariant();
        var exists = await _db.Sports.AnyAsync(s => s.Code == code, ct);
        if (exists)
            return BadRequest(new { message = "A sport with this code already exists." });

        var sport = new Sport
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.Sports.Add(sport);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetActive), new { sport.Id, sport.Code, sport.Name, sport.IsActive });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SportUpdateDto dto, CancellationToken ct)
    {
        var sport = await _db.Sports.FindAsync([id], ct);
        if (sport is null) return NotFound();
        if (!dto.IsActive && SportRules.IsProtected(sport))
        {
            return Conflict(SportRules.ProtectedPayload(
                "Table tennis cannot be deactivated (search defaults to it)."));
        }

        sport.Name = dto.Name.Trim();
        sport.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record SportCreateDto(string Code, string Name);
public record SportUpdateDto(string Name, bool IsActive);
