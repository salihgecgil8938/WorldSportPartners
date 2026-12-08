using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminUsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = _db.UserProfiles.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.DisplayName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.PreferredVenue != null && u.PreferredVenue.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                u.Email,
                u.IsActive,
                u.IsAdmin,
                u.IsCoach,
                u.IsAthlete,
                u.CoachStartYear,
                u.AthleteStartYear,
                u.CoachHourlyRate,
                u.CoachHourlyCurrency,
                u.CreatedAt,
                u.LocationId,
                u.PreferredVenue,
                u.OverallRating,
                u.RatingCount
            })
            .ToListAsync(ct);

        return Ok(Paging.Result(items, total, page, pageSize));
    }

    [HttpPost("{id:guid}/active")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveDto dto, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FindAsync([id], ct);
        if (user is null) return NotFound();
        user.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record SetActiveDto(bool IsActive);
