using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private const int AboutMinLength = 20;
    private readonly AppDbContext _db;

    public AdminUsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] string? type,
        [FromQuery] string? active,
        [FromQuery] Guid? locationId,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var query = _db.UserProfiles.AsNoTracking().AsQueryable();

        if (!includeDeleted)
            query = query.Where(u => u.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.DisplayName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.PreferredVenue != null && u.PreferredVenue.ToLower().Contains(term)) ||
                u.AboutText.ToLower().Contains(term) ||
                u.SportProfiles.Any(sp => sp.Club != null && sp.Club.ToLower().Contains(term)));
        }

        // type: coach | athlete | both | admin | none
        if (!string.IsNullOrWhiteSpace(type))
        {
            switch (type.Trim().ToLowerInvariant())
            {
                case "coach":
                    query = query.Where(u => u.IsCoach && !u.IsAthlete);
                    break;
                case "athlete":
                    query = query.Where(u => u.IsAthlete && !u.IsCoach);
                    break;
                case "both":
                    query = query.Where(u => u.IsCoach && u.IsAthlete);
                    break;
                case "admin":
                    query = query.Where(u => u.IsAdmin);
                    break;
                case "none":
                    query = query.Where(u => !u.IsCoach && !u.IsAthlete && !u.IsAdmin);
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(active))
        {
            switch (active.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "active":
                    query = query.Where(u => u.IsActive);
                    break;
                case "false":
                case "0":
                case "inactive":
                    query = query.Where(u => !u.IsActive);
                    break;
            }
        }

        if (locationId is Guid loc)
            query = query.Where(u => u.LocationId == loc);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.IdentityUserId,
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
                u.DeletedAt,
                u.LocationId,
                u.PreferredVenue,
                u.OverallRating,
                u.RatingCount
            })
            .ToListAsync(ct);

        return Ok(Paging.Result(items, total, page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<object>> Get(Guid id, CancellationToken ct)
    {
        var u = await _db.UserProfiles.AsNoTracking()
            .Include(x => x.SportProfiles)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound();
        var club = u.SportProfiles.Select(s => s.Club).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
        return Ok(MapDetail(u, club));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<object>> Update(Guid id, [FromBody] AdminUserUpdateDto dto, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();
        if (user.DeletedAt != null)
            return BadRequest(new { message = "Cannot edit a soft-deleted user. Restore first." });

        var about = (dto.AboutText ?? "").Trim();
        if (about.Length < AboutMinLength)
            return BadRequest(new { message = $"About text must be at least {AboutMinLength} characters." });

        var isCoach = dto.IsCoach;
        var isAthlete = dto.IsAthlete;
        if (!isCoach && !isAthlete)
            return BadRequest(new { message = "User must be a coach and/or athlete." });

        if (isCoach && dto.CoachStartYear is null)
            return BadRequest(new { message = "Coach start year is required." });
        if (isAthlete && dto.AthleteStartYear is null)
            return BadRequest(new { message = "Athlete start year is required." });

        if (dto.LocationId is Guid lid)
        {
            var locOk = await _db.Locations.AsNoTracking().AnyAsync(l => l.Id == lid && l.IsActive, ct);
            if (!locOk) return BadRequest(new { message = "Invalid location." });
            user.LocationId = lid;
        }
        else
        {
            user.LocationId = null;
        }

        user.DisplayName = dto.DisplayName.Trim();
        user.AboutText = about;
        user.PreferredVenue = string.IsNullOrWhiteSpace(dto.PreferredVenue) ? null : dto.PreferredVenue.Trim();
        user.IsCoach = isCoach;
        user.IsAthlete = isAthlete;
        user.CoachStartYear = isCoach ? dto.CoachStartYear : null;
        user.AthleteStartYear = isAthlete ? dto.AthleteStartYear : null;
        user.CoachHourlyRate = isCoach ? dto.CoachHourlyRate : null;
        user.CoachHourlyCurrency = isCoach && !string.IsNullOrWhiteSpace(dto.CoachHourlyCurrency)
            ? dto.CoachHourlyCurrency.Trim().ToUpperInvariant()
            : null;
        user.IsActive = dto.IsActive;

        // Club lives on SportProfile for table tennis — update primary sport profile if present.
        if (dto.Club != null)
        {
            var sp = await _db.SportProfiles.FirstOrDefaultAsync(s => s.UserProfileId == user.Id, ct);
            if (sp != null)
                sp.Club = string.IsNullOrWhiteSpace(dto.Club) ? null : dto.Club.Trim();
        }

        await _db.SaveChangesAsync(ct);
        var club = await _db.SportProfiles.AsNoTracking()
            .Where(s => s.UserProfileId == user.Id)
            .Select(s => s.Club)
            .FirstOrDefaultAsync(ct);
        return Ok(MapDetail(user, club));
    }

    [HttpPost("{id:guid}/active")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveDto dto, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FindAsync([id], ct);
        if (user is null) return NotFound();
        if (user.DeletedAt != null)
            return BadRequest(new { message = "Cannot change active state of a soft-deleted user. Restore first." });

        if (IsSelf(user) && !dto.IsActive)
            return BadRequest(new { message = "You cannot deactivate your own admin account." });

        user.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/soft-delete")]
    public async Task<IActionResult> SoftDelete(Guid id, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FindAsync([id], ct);
        if (user is null) return NotFound();
        if (user.DeletedAt != null) return NoContent();

        if (IsSelf(user))
            return BadRequest(new { message = "You cannot delete your own admin account." });

        if (user.IsAdmin)
        {
            var otherAdmins = await _db.UserProfiles.CountAsync(
                u => u.IsAdmin && u.DeletedAt == null && u.Id != id, ct);
            if (otherAdmins == 0)
                return BadRequest(new { message = "Cannot delete the last admin account." });
        }

        user.DeletedAt = DateTimeOffset.UtcNow;
        user.IsActive = false;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FindAsync([id], ct);
        if (user is null) return NotFound();
        user.DeletedAt = null;
        // Leave IsActive as-is (false after soft-delete); admin can re-activate explicitly.
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private bool IsSelf(UserProfile user)
    {
        var sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrEmpty(sub) &&
               string.Equals(user.IdentityUserId, sub, StringComparison.Ordinal);
    }

    private static object MapDetail(UserProfile u, string? club) => new
    {
        u.Id,
        u.IdentityUserId,
        u.DisplayName,
        u.Email,
        u.AboutText,
        Club = club,
        u.IsActive,
        u.IsAdmin,
        u.IsCoach,
        u.IsAthlete,
        u.CoachStartYear,
        u.AthleteStartYear,
        u.CoachHourlyRate,
        u.CoachHourlyCurrency,
        u.CreatedAt,
        u.DeletedAt,
        u.LocationId,
        u.PreferredVenue,
        u.OverallRating,
        u.RatingCount,
        u.ConsentVersion,
        u.PrivacyConsentAt,
        u.MessagingRulesConsentAt
    };
}

public record SetActiveDto(bool IsActive);

public record AdminUserUpdateDto(
    string DisplayName,
    string AboutText,
    Guid? LocationId,
    string? PreferredVenue,
    string? Club,
    bool IsCoach,
    bool IsAthlete,
    int? CoachStartYear,
    int? AthleteStartYear,
    decimal? CoachHourlyRate,
    string? CoachHourlyCurrency,
    bool IsActive);
