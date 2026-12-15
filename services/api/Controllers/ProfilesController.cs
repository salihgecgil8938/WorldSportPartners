using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Application.Profiles;
using WorldSportPartners.Domain;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProfilesController : ControllerBase
{
    private const int AboutMinLength = 20;
    public const string CurrentConsentVersion = "2026-12-02";
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly HomeSnapshotCache _homeCache;

    public ProfilesController(AppDbContext db, IConfiguration configuration, HomeSnapshotCache homeCache)
    {
        _db = db;
        _configuration = configuration;
        _homeCache = homeCache;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub");

    /// <summary>
    /// Called by Identity after registration to create the athlete profile before first login.
    /// Protected by shared Bootstrap:Key header (not end-user auth).
    /// </summary>
    [HttpPost("bootstrap")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Bootstrap([FromBody] ProfileBootstrapDto dto, CancellationToken ct)
    {
        var expected = _configuration["Bootstrap:Key"] ?? "";
        var provided = Request.Headers["X-Bootstrap-Key"].FirstOrDefault();
        var env = _configuration["ASPNETCORE_ENVIRONMENT"]
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "";
        var isDev = string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase);
        if (!isDev && (string.IsNullOrWhiteSpace(expected) || expected is "dev-bootstrap-key"))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Bootstrap is not configured." });
        if (string.IsNullOrWhiteSpace(expected) || !string.Equals(expected, provided, StringComparison.Ordinal))
            return Unauthorized(new { message = "Invalid bootstrap key." });

        if (string.IsNullOrWhiteSpace(dto.IdentityUserId) || string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { message = "Identity user and email are required." });
        if (string.IsNullOrWhiteSpace(dto.DisplayName))
            return BadRequest(new { message = "Display name is required." });

        var email = dto.Email.Trim().ToLowerInvariant();
        var about = (dto.AboutText ?? string.Empty).Trim();
        if (about.Length < AboutMinLength)
            return BadRequest(new { message = $"About / sports history must be at least {AboutMinLength} characters." });
        if (dto.SportId == Guid.Empty)
            return BadRequest(new { message = "Sport is required." });
        if (!dto.LocationId.HasValue || dto.LocationId == Guid.Empty)
            return BadRequest(new { message = "Country and city are required." });
        if (!dto.AcceptPrivacy || !dto.AcceptMessagingRules)
            return BadRequest(new { message = "Privacy and messaging-rules consent are required." });

        var isCoach = dto.IsCoach;
        var isAthlete = dto.IsAthlete;
        // Legacy clients that omit roles → athlete.
        if (!isCoach && !isAthlete) isAthlete = true;

        var roleError = ProfileRoleRules.Validate(
            isCoach, isAthlete, dto.CoachStartYear, dto.AthleteStartYear,
            dto.CoachHourlyRate, dto.CoachHourlyCurrency);
        if (roleError is not null) return BadRequest(new { message = roleError });

        var sportExists = await _db.Sports.AsNoTracking().AnyAsync(s => s.Id == dto.SportId && s.IsActive, ct);
        if (!sportExists) return BadRequest(new { message = "Sport not found." });

        var location = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == dto.LocationId.Value && l.IsActive, ct);
        if (location is null)
            return BadRequest(new { message = "Unknown location." });
        if (location.Level != 1)
            return BadRequest(new { message = "Select a city (country alone is not enough)." });

        var emailTaken = await _db.UserProfiles.AsNoTracking().AnyAsync(
            p => p.Email.ToLower() == email && p.IdentityUserId != dto.IdentityUserId.Trim(), ct);
        if (emailTaken)
            return Conflict(new { message = "An account with this email already exists." });

        var existing = await _db.UserProfiles
            .Include(p => p.SportProfiles)
            .FirstOrDefaultAsync(p => p.IdentityUserId == dto.IdentityUserId, ct);

        if (existing is null)
        {
            existing = new UserProfile
            {
                Id = Guid.NewGuid(),
                IdentityUserId = dto.IdentityUserId.Trim(),
                Email = email,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.UserProfiles.Add(existing);
        }

        existing.DisplayName = dto.DisplayName.Trim();
        existing.Email = email;
        existing.AboutText = about;
        existing.LocationId = dto.LocationId;
        existing.PreferredVenue = string.IsNullOrWhiteSpace(dto.PreferredVenue) ? null : dto.PreferredVenue.Trim();
        await ApplyRolesWithCountryAsync(existing, isCoach, isAthlete, dto.CoachStartYear, dto.AthleteStartYear,
            dto.CoachHourlyRate, dto.CoachHourlyCurrency, location, ct);
        var now = DateTimeOffset.UtcNow;
        existing.PrivacyConsentAt = now;
        existing.MessagingRulesConsentAt = now;
        existing.ConsentVersion = CurrentConsentVersion;

        var sp = existing.SportProfiles.FirstOrDefault(s => s.SportId == dto.SportId);
        if (sp is null)
        {
            sp = new SportProfile
            {
                Id = Guid.NewGuid(),
                UserProfileId = existing.Id,
                SportId = dto.SportId
            };
            existing.SportProfiles.Add(sp);
        }
        sp.Level = string.IsNullOrWhiteSpace(dto.Level) ? "intermediate" : dto.Level.Trim();
        sp.Club = string.IsNullOrWhiteSpace(dto.Club) ? null : dto.Club.Trim();

        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateHome();
        return Ok(new { existing.Id, existing.IdentityUserId });
    }

    [HttpGet("me")]
    public async Task<ActionResult<object>> Me(CancellationToken ct)
    {
        var uid = UserId;
        if (string.IsNullOrEmpty(uid)) return Unauthorized();

        var profile = await _db.UserProfiles.AsNoTracking()
            .Include(p => p.SportProfiles)
            .Include(p => p.Location)
            .Include(p => p.Availabilities).ThenInclude(a => a.Location)
            .FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);

        if (profile is null) return NotFound(new { message = "Profile not found. Complete onboarding." });

        return Ok(Map(profile));
    }

    /// <summary>
    /// Lightweight counts for the authenticated nav: pending incoming requests + unread chat.
    /// </summary>
    [HttpGet("me/nav-badges")]
    public async Task<ActionResult<object>> NavBadges(CancellationToken ct)
    {
        var uid = UserId;
        if (string.IsNullOrEmpty(uid)) return Unauthorized();

        var meId = await _db.UserProfiles.AsNoTracking()
            .Where(p => p.IdentityUserId == uid)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(ct);
        if (meId is null) return NotFound(new { message = "Profile not found." });

        var pendingRequests = await _db.PartnerRequests.AsNoTracking()
            .CountAsync(r =>
                r.ToUserProfileId == meId.Value &&
                r.Status == PartnerRequestStatus.Pending, ct);

        var acceptedIds = await _db.PartnerRequests.AsNoTracking()
            .Where(r =>
                r.Status == PartnerRequestStatus.Accepted &&
                (r.FromUserProfileId == meId.Value || r.ToUserProfileId == meId.Value))
            .Select(r => r.Id)
            .ToListAsync(ct);

        var unreadMessages = 0;
        if (acceptedIds.Count > 0)
        {
            unreadMessages = await _db.ChatMessages.AsNoTracking()
                .CountAsync(m =>
                    acceptedIds.Contains(m.PartnerRequestId) &&
                    m.SenderProfileId != meId.Value &&
                    !m.IsRead, ct);
        }

        return Ok(new { pendingRequests, unreadMessages });
    }

    /// <summary>
    /// Accept privacy + messaging rules on the Messages page (required before chat).
    /// </summary>
    [HttpPost("me/consents")]
    public async Task<ActionResult<object>> AcceptConsents([FromBody] ProfileConsentDto dto, CancellationToken ct)
    {
        var me = await RequireMe(ct);
        if (me is null) return Unauthorized();
        if (!dto.AcceptPrivacy || !dto.AcceptMessagingRules)
            return BadRequest(new { message = "Both privacy and messaging-rules consent are required." });

        var now = DateTimeOffset.UtcNow;
        me.PrivacyConsentAt = now;
        me.MessagingRulesConsentAt = now;
        me.MessagingPageConsentAt = now;
        me.ConsentVersion = CurrentConsentVersion;
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            privacyConsent = true,
            messagingRulesConsent = true,
            messagingPageConsent = true,
            consentVersion = me.ConsentVersion,
            privacyConsentAt = me.PrivacyConsentAt,
            messagingRulesConsentAt = me.MessagingRulesConsentAt,
            messagingPageConsentAt = me.MessagingPageConsentAt
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<object>> GetPublic(Guid id, CancellationToken ct)
    {
        var profile = await _db.UserProfiles.AsNoTracking()
            .Include(p => p.SportProfiles)
            .Include(p => p.Location)
            .Include(p => p.Availabilities).ThenInclude(a => a.Location)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct);
        if (profile is null) return NotFound();
        return Ok(MapPublic(profile));
    }

    [HttpPut("me")]
    public async Task<ActionResult<object>> UpsertMe([FromBody] ProfileUpsertDto dto, CancellationToken ct)
    {
        var uid = UserId;
        if (string.IsNullOrEmpty(uid)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(dto.DisplayName))
            return BadRequest(new { message = "Display name is required." });

        var about = (dto.AboutText ?? string.Empty).Trim();
        if (about.Length < AboutMinLength)
            return BadRequest(new { message = $"About / sports history must be at least {AboutMinLength} characters." });

        var email = (User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? dto.Email ?? "")
            .Trim()
            .ToLowerInvariant();
        var profile = await _db.UserProfiles
            .Include(p => p.SportProfiles)
            .Include(p => p.Availabilities).ThenInclude(a => a.Location)
            .FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);

        if (!string.IsNullOrWhiteSpace(email))
        {
            var emailTaken = await _db.UserProfiles.AsNoTracking().AnyAsync(
                p => p.Email.ToLower() == email && p.IdentityUserId != uid, ct);
            if (emailTaken)
                return Conflict(new { message = "An account with this email already exists." });
        }

        if (profile is null)
        {
            profile = new UserProfile
            {
                Id = Guid.NewGuid(),
                IdentityUserId = uid,
                Email = email,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.UserProfiles.Add(profile);
        }

        if (!dto.LocationId.HasValue || dto.LocationId == Guid.Empty)
            return BadRequest(new { message = "Country and city are required." });
        var loc = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == dto.LocationId.Value && l.IsActive, ct);
        if (loc is null)
            return BadRequest(new { message = "Unknown location." });
        if (loc.Level != 1)
            return BadRequest(new { message = "Select a city (country alone is not enough)." });

        var isCoach = dto.IsCoach;
        var isAthlete = dto.IsAthlete;
        if (!isCoach && !isAthlete) isAthlete = true;

        var roleError = ProfileRoleRules.Validate(
            isCoach, isAthlete, dto.CoachStartYear, dto.AthleteStartYear,
            dto.CoachHourlyRate, dto.CoachHourlyCurrency);
        if (roleError is not null) return BadRequest(new { message = roleError });

        profile.DisplayName = dto.DisplayName.Trim();
        profile.LocationId = dto.LocationId;
        profile.PreferredVenue = string.IsNullOrWhiteSpace(dto.PreferredVenue) ? null : dto.PreferredVenue.Trim();
        profile.AboutText = about;
        if (!string.IsNullOrWhiteSpace(email)) profile.Email = email;
        await ApplyRolesWithCountryAsync(profile, isCoach, isAthlete, dto.CoachStartYear, dto.AthleteStartYear,
            dto.CoachHourlyRate, dto.CoachHourlyCurrency, loc, ct);

        if (dto.SportId.HasValue)
        {
            var sp = profile.SportProfiles.FirstOrDefault(s => s.SportId == dto.SportId.Value);
            if (sp is null)
            {
                sp = new SportProfile
                {
                    Id = Guid.NewGuid(),
                    UserProfileId = profile.Id,
                    SportId = dto.SportId.Value
                };
                profile.SportProfiles.Add(sp);
            }
            sp.Level = dto.Level;
            sp.Club = dto.Club;
            sp.Availability = dto.Availability;
        }

        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateHome();

        await _db.Entry(profile).Reference(p => p.Location).LoadAsync(ct);
        await _db.Entry(profile).Collection(p => p.Availabilities).Query().Include(a => a.Location).LoadAsync(ct);
        return Ok(Map(profile));
    }

    [HttpGet("me/availabilities")]
    public async Task<ActionResult<IEnumerable<object>>> ListAvailabilities(CancellationToken ct)
    {
        var me = await RequireMe(ct);
        if (me is null) return Unauthorized();

        var items = await _db.UserLocationAvailabilities.AsNoTracking()
            .Include(a => a.Location)
            .Where(a => a.UserProfileId == me.Id)
            .OrderBy(a => a.FromDate)
            .Select(a => MapAvailability(a))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("me/availabilities")]
    public async Task<ActionResult<object>> AddAvailability([FromBody] AvailabilityDto dto, CancellationToken ct)
    {
        var me = await RequireMe(ct);
        if (me is null) return Unauthorized();

        if (dto.ToDate < dto.FromDate)
            return BadRequest(new { message = "toDate must be on or after fromDate." });
        if (!await _db.Locations.AnyAsync(l => l.Id == dto.LocationId, ct))
            return BadRequest(new { message = "Unknown location." });

        var row = new UserLocationAvailability
        {
            Id = Guid.NewGuid(),
            UserProfileId = me.Id,
            LocationId = dto.LocationId,
            VenueName = string.IsNullOrWhiteSpace(dto.VenueName) ? null : dto.VenueName.Trim(),
            FromDate = dto.FromDate,
            ToDate = dto.ToDate,
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.UserLocationAvailabilities.Add(row);
        await _db.SaveChangesAsync(ct);
        await _db.Entry(row).Reference(a => a.Location).LoadAsync(ct);
        return Ok(MapAvailability(row));
    }

    [HttpDelete("me/availabilities/{id:guid}")]
    public async Task<IActionResult> DeleteAvailability(Guid id, CancellationToken ct)
    {
        var me = await RequireMe(ct);
        if (me is null) return Unauthorized();

        var row = await _db.UserLocationAvailabilities.FirstOrDefaultAsync(a => a.Id == id && a.UserProfileId == me.Id, ct);
        if (row is null) return NotFound();
        _db.UserLocationAvailabilities.Remove(row);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<UserProfile?> RequireMe(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    [HttpGet("currency-default")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> CurrencyDefault([FromQuery] Guid locationId, CancellationToken ct)
    {
        var loc = await _db.Locations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == locationId, ct);
        if (loc is null) return NotFound();
        string? countryCode = loc.Code;
        if (loc.Level == 1 && loc.ParentId.HasValue)
        {
            var country = await _db.Locations.AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == loc.ParentId.Value, ct);
            countryCode = country?.Code;
        }
        else if (loc.Level != 0)
        {
            countryCode = null;
        }
        return Ok(new { currency = CurrencyDefaults.FromCountryCode(countryCode), countryCode });
    }

    private async Task ApplyRolesWithCountryAsync(
        UserProfile profile,
        bool isCoach,
        bool isAthlete,
        int? coachStartYear,
        int? athleteStartYear,
        decimal? coachHourlyRate,
        string? coachHourlyCurrency,
        Location city,
        CancellationToken ct)
    {
        string? countryCode = null;
        if (city.Level == 0) countryCode = city.Code;
        else if (city.ParentId.HasValue)
        {
            countryCode = await _db.Locations.AsNoTracking()
                .Where(l => l.Id == city.ParentId.Value)
                .Select(l => l.Code)
                .FirstOrDefaultAsync(ct);
        }

        profile.IsCoach = isCoach;
        profile.IsAthlete = isAthlete;
        profile.CoachStartYear = isCoach ? coachStartYear : null;
        profile.AthleteStartYear = isAthlete ? athleteStartYear : null;

        if (!isCoach)
        {
            profile.CoachHourlyRate = null;
            profile.CoachHourlyCurrency = null;
            return;
        }

        var currency = ProfileRoleRules.NormalizeCurrency(coachHourlyCurrency);
        if (string.IsNullOrEmpty(currency))
            currency = CurrencyDefaults.FromCountryCode(countryCode);

        profile.CoachHourlyCurrency = currency;
        profile.CoachHourlyRate = coachHourlyRate;
    }

    private static object MapRoles(UserProfile p) => new
    {
        p.IsCoach,
        p.IsAthlete,
        p.CoachStartYear,
        p.AthleteStartYear,
        p.CoachHourlyRate,
        p.CoachHourlyCurrency
    };

    private static object MapPublic(UserProfile p) => new
    {
        p.Id,
        p.DisplayName,
        p.LocationId,
        p.PreferredVenue,
        p.AboutText,
        Roles = MapRoles(p),
        Location = p.Location is null ? null : new { p.Location.Id, p.Location.Code, p.Location.NameEn, p.Location.NameTr, p.Location.Level, p.Location.ParentId },
        Ratings = new
        {
            p.OverallRating,
            p.RatingCount,
            p.AvgReliability,
            p.AvgSkillMatch,
            p.AvgSportsmanship,
            p.AvgCommunication
        },
        SportProfiles = p.SportProfiles.Select(s => new { s.Id, s.SportId, s.Level, s.Club, s.Availability }),
        Availabilities = p.Availabilities
            .OrderBy(a => a.FromDate)
            .Select(MapAvailability)
    };

    private static object Map(UserProfile p) => new
    {
        p.Id,
        p.DisplayName,
        p.Email,
        p.LocationId,
        p.PreferredVenue,
        p.AboutText,
        p.IsAdmin,
        Roles = MapRoles(p),
        Consents = new
        {
            Version = CurrentConsentVersion,
            AcceptedVersion = p.ConsentVersion,
            Privacy = p.PrivacyConsentAt.HasValue,
            MessagingRules = p.MessagingRulesConsentAt.HasValue,
            MessagingPage = p.MessagingPageConsentAt.HasValue,
            PrivacyConsentAt = p.PrivacyConsentAt,
            MessagingRulesConsentAt = p.MessagingRulesConsentAt,
            MessagingPageConsentAt = p.MessagingPageConsentAt
        },
        Location = p.Location is null ? null : new { p.Location.Id, p.Location.Code, p.Location.NameEn, p.Location.NameTr, p.Location.Level, p.Location.ParentId },
        Ratings = new
        {
            p.OverallRating,
            p.RatingCount,
            p.AvgReliability,
            p.AvgSkillMatch,
            p.AvgSportsmanship,
            p.AvgCommunication
        },
        SportProfiles = p.SportProfiles.Select(s => new { s.Id, s.SportId, s.Level, s.Club, s.Availability }),
        Availabilities = p.Availabilities
            .OrderBy(a => a.FromDate)
            .Select(MapAvailability)
    };

    private static object MapAvailability(UserLocationAvailability a) => new
    {
        a.Id,
        a.LocationId,
        a.VenueName,
        a.FromDate,
        a.ToDate,
        a.Note,
        Location = a.Location is null ? null : new { a.Location.Id, a.Location.Code, a.Location.NameEn, a.Location.NameTr, a.Location.Level }
    };
}

public record ProfileUpsertDto(
    string DisplayName,
    Guid? LocationId,
    Guid? SportId,
    string? Level,
    string? Club,
    string? Availability,
    string? PreferredVenue,
    string? AboutText,
    string? Email,
    bool IsCoach = false,
    bool IsAthlete = true,
    int? CoachStartYear = null,
    int? AthleteStartYear = null,
    decimal? CoachHourlyRate = null,
    string? CoachHourlyCurrency = null);

public record ProfileBootstrapDto(
    string IdentityUserId,
    string Email,
    string DisplayName,
    string AboutText,
    Guid SportId,
    string? Level,
    Guid? LocationId,
    string? PreferredVenue,
    string? Club,
    bool AcceptPrivacy = false,
    bool AcceptMessagingRules = false,
    bool IsCoach = false,
    bool IsAthlete = true,
    int? CoachStartYear = null,
    int? AthleteStartYear = null,
    decimal? CoachHourlyRate = null,
    string? CoachHourlyCurrency = null);

public record ProfileConsentDto(bool AcceptPrivacy, bool AcceptMessagingRules);

public record AvailabilityDto(
    Guid LocationId,
    DateOnly FromDate,
    DateOnly ToDate,
    string? VenueName,
    string? Note);
