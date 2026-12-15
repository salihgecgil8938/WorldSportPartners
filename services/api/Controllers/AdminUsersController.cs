using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private const int AboutMinLength = 20;
    private readonly AppDbContext _db;
    private readonly ILogger<AdminUsersController> _logger;
    private readonly HomeSnapshotCache _homeCache;

    public AdminUsersController(AppDbContext db, ILogger<AdminUsersController> logger, HomeSnapshotCache homeCache)
    {
        _db = db;
        _logger = logger;
        _homeCache = homeCache;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] string? type,
        [FromQuery] string? active,
        [FromQuery] Guid? locationId,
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
                case "bot":
                    query = query.Where(u => u.IsBot);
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
                u.IsBot,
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

        if (IsSelf(user) && !dto.IsActive)
            return BadRequest(new { message = "You cannot deactivate your own admin account." });

        user.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Hard-delete profile and related domain rows. Caller should also delete the Identity user.
    /// Returns identityUserId so the admin SPA can finish the Identity wipe.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<object>> HardDelete(Guid id, CancellationToken ct)
    {
        var user = await _db.UserProfiles.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();

        if (IsSelf(user))
            return BadRequest(new { message = "You cannot delete your own admin account." });

        if (user.IsAdmin)
        {
            var otherAdmins = await _db.UserProfiles.CountAsync(u => u.IsAdmin && u.Id != id, ct);
            if (otherAdmins == 0)
                return BadRequest(new { message = "Cannot delete the last admin account." });
        }

        var identityUserId = user.IdentityUserId;
        var requestIds = await _db.PartnerRequests
            .Where(r => r.FromUserProfileId == id || r.ToUserProfileId == id)
            .Select(r => r.Id)
            .ToListAsync(ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Restrict FKs: ratings → sessions/users, chat sender, session creator, partner request sides.
            await _db.PartnerRatings
                .Where(r => r.FromUserProfileId == id || r.ToUserProfileId == id)
                .ExecuteDeleteAsync(ct);

            var sessionIds = await _db.TrainingSessions
                .Where(s => s.CreatedByProfileId == id || requestIds.Contains(s.PartnerRequestId))
                .Select(s => s.Id)
                .ToListAsync(ct);

            if (sessionIds.Count > 0)
            {
                await _db.PartnerRatings
                    .Where(r => sessionIds.Contains(r.TrainingSessionId))
                    .ExecuteDeleteAsync(ct);
            }

            await _db.ChatMessages
                .Where(m => m.SenderProfileId == id || requestIds.Contains(m.PartnerRequestId))
                .ExecuteDeleteAsync(ct);

            if (sessionIds.Count > 0)
            {
                await _db.TrainingSessions
                    .Where(s => sessionIds.Contains(s.Id))
                    .ExecuteDeleteAsync(ct);
            }

            if (requestIds.Count > 0)
            {
                await _db.PartnerRequests
                    .Where(r => requestIds.Contains(r.Id))
                    .ExecuteDeleteAsync(ct);
            }

            await _db.UrgentPartnerPosts.Where(p => p.UserProfileId == id).ExecuteDeleteAsync(ct);
            await _db.ContactInquiries.Where(c => c.UserProfileId == id).ExecuteDeleteAsync(ct);

            // Cascades: sport_profiles, notifications, user_location_availabilities
            await _db.UserProfiles.Where(u => u.Id == id).ExecuteDeleteAsync(ct);

            await tx.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(ct);
            _logger.LogError(ex, "Hard-delete failed for profile {ProfileId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Hard delete failed. No changes were committed." });
        }

        _homeCache.InvalidateHome();
        _logger.LogInformation("Hard-deleted profile {ProfileId} (identity {IdentityUserId})", id, identityUserId);
        return Ok(new { identityUserId, message = "Profile deleted. Delete the Identity user next." });
    }


    /// <summary>
    /// Hard-delete every IsBot profile (seed/demo). No Identity users exist for these.
    /// </summary>
    [HttpDelete("bots")]
    public async Task<ActionResult<object>> PurgeBots(CancellationToken ct)
    {
        var botIds = await _db.UserProfiles.AsNoTracking()
            .Where(u => u.IsBot)
            .Select(u => u.Id)
            .ToListAsync(ct);
        if (botIds.Count == 0)
            return Ok(new { deleted = 0, message = "No bot profiles found." });

        var requestIds = await _db.PartnerRequests
            .Where(r => botIds.Contains(r.FromUserProfileId) || botIds.Contains(r.ToUserProfileId))
            .Select(r => r.Id)
            .ToListAsync(ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await _db.PartnerRatings
                .Where(r => botIds.Contains(r.FromUserProfileId) || botIds.Contains(r.ToUserProfileId))
                .ExecuteDeleteAsync(ct);

            var sessionIds = await _db.TrainingSessions
                .Where(s => botIds.Contains(s.CreatedByProfileId) || requestIds.Contains(s.PartnerRequestId))
                .Select(s => s.Id)
                .ToListAsync(ct);

            if (sessionIds.Count > 0)
            {
                await _db.PartnerRatings
                    .Where(r => sessionIds.Contains(r.TrainingSessionId))
                    .ExecuteDeleteAsync(ct);
                await _db.TrainingSessions
                    .Where(s => sessionIds.Contains(s.Id))
                    .ExecuteDeleteAsync(ct);
            }

            await _db.ChatMessages
                .Where(m => botIds.Contains(m.SenderProfileId) || requestIds.Contains(m.PartnerRequestId))
                .ExecuteDeleteAsync(ct);

            if (requestIds.Count > 0)
            {
                await _db.PartnerRequests
                    .Where(r => requestIds.Contains(r.Id))
                    .ExecuteDeleteAsync(ct);
            }

            await _db.UrgentPartnerPosts.Where(p => botIds.Contains(p.UserProfileId)).ExecuteDeleteAsync(ct);
            await _db.ContactInquiries.Where(c => c.UserProfileId != null && botIds.Contains(c.UserProfileId.Value)).ExecuteDeleteAsync(ct);
            await _db.Notifications.Where(n => botIds.Contains(n.UserProfileId)).ExecuteDeleteAsync(ct);
            await _db.UserLocationAvailabilities.Where(a => botIds.Contains(a.UserProfileId)).ExecuteDeleteAsync(ct);
            await _db.SportProfiles.Where(s => botIds.Contains(s.UserProfileId)).ExecuteDeleteAsync(ct);
            await _db.UserProfiles.Where(u => botIds.Contains(u.Id)).ExecuteDeleteAsync(ct);

            await tx.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(ct);
            _logger.LogError(ex, "Bot purge failed");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Bot purge failed. No changes were committed." });
        }

        _homeCache.InvalidateAll();
        _logger.LogInformation("Purged {Count} bot profile(s).", botIds.Count);
        return Ok(new { deleted = botIds.Count, message = $"Deleted {botIds.Count} bot profile(s)." });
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
        u.IsBot,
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
