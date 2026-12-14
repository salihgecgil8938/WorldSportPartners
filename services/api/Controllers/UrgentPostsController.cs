using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/urgent-posts")]
public class UrgentPostsController : ControllerBase
{
    public static readonly TimeSpan MinLead = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MaxLead = TimeSpan.FromHours(24);
    public static readonly TimeSpan PlayWindow = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(4);
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(10);
    public const int MaxPostsPerDay = 8;

    private readonly AppDbContext _db;
    private readonly HomeSnapshotCache _homeCache;

    public UrgentPostsController(AppDbContext db, HomeSnapshotCache homeCache)
    {
        _db = db;
        _homeCache = homeCache;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    private static IQueryable<UrgentPartnerPost> Active(IQueryable<UrgentPartnerPost> q, DateTimeOffset now) =>
        q.Where(p =>
            p.CancelledAt == null &&
            p.HiddenAt == null &&
            p.ExpiresAt > now &&
            p.UserProfile.IsActive &&
            p.UserProfile.DeletedAt == null &&
            !p.UserProfile.IsAdmin);

    [HttpGet("teaser")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Teaser(CancellationToken ct)
    {
        Response.Headers.CacheControl = "public, max-age=15";
        return Ok(await _homeCache.GetUrgentTeaserAsync(ct));
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (GatePoster(me) is { } gate) return gate;
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var now = DateTimeOffset.UtcNow;

        var q = Active(_db.UrgentPartnerPosts.AsNoTracking(), now)
            .Include(p => p.UserProfile)
            .Include(p => p.CityLocation)
                .ThenInclude(c => c!.Parent)
            .OrderByDescending(p => p.CreatedAt);

        var total = await q.CountAsync(ct);
        var rows = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var items = rows.Select(p => Map(p, me!.Id)).ToList();
        return Ok(Paging.Result(items, total, page, pageSize));
    }

    [HttpPost]
    public async Task<ActionResult<object>> Create([FromBody] UrgentPostCreateDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (GatePoster(me) is { } gate) return gate;
        var profile = me!;
        var now = DateTimeOffset.UtcNow;

        if (dto.CityLocationId == Guid.Empty)
            return BadRequest(new { message = "City is required.", code = "city_required" });

        var playAt = dto.PlayAt.ToUniversalTime();
        if (playAt < now + MinLead - TimeSpan.FromMinutes(1))
            return BadRequest(new { message = "Play time must be at least 15 minutes from now.", code = "play_at_soon" });
        if (playAt > now + MaxLead + TimeSpan.FromMinutes(1))
            return BadRequest(new { message = "Play time must be within 24 hours.", code = "play_at_far" });

        var city = await _db.Locations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == dto.CityLocationId, ct);
        if (city is null || !city.IsActive || city.Level != 1)
            return BadRequest(new { message = "Select a city.", code = "city_required" });

        var hasActive = await Active(_db.UrgentPartnerPosts, now)
            .AnyAsync(p => p.UserProfileId == profile.Id, ct);
        if (hasActive)
            return Conflict(new { message = "You already have an active urgent post.", code = "already_active" });

        var since = now - TimeSpan.FromHours(24);
        var dayCount = await _db.UrgentPartnerPosts.CountAsync(
            p => p.UserProfileId == profile.Id && p.CreatedAt >= since, ct);
        if (dayCount >= MaxPostsPerDay)
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { message = "Too many urgent posts in 24 hours.", code = "rate_limited" });

        var last = await _db.UrgentPartnerPosts.AsNoTracking()
            .Where(p => p.UserProfileId == profile.Id)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => (DateTimeOffset?)p.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (last is { } lastAt && now - lastAt < Cooldown)
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { message = "Please wait before posting again.", code = "rate_limited" });

        var expiresAt = playAt + PlayWindow;
        var maxAgeAt = now + MaxAge;
        if (expiresAt > maxAgeAt) expiresAt = maxAgeAt;

        var post = new UrgentPartnerPost
        {
            Id = Guid.NewGuid(),
            UserProfileId = profile.Id,
            SportId = SportSeed.TableTennisId,
            CityLocationId = city.Id,
            PlayAt = playAt,
            CreatedAt = now,
            ExpiresAt = expiresAt
        };
        _db.UrgentPartnerPosts.Add(post);
        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateUrgent();

        var loaded = await _db.UrgentPartnerPosts.AsNoTracking()
            .Include(p => p.UserProfile)
            .Include(p => p.CityLocation)
                .ThenInclude(c => c!.Parent)
            .FirstAsync(p => p.Id == post.Id, ct);
        return Ok(Map(loaded, profile.Id));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (GatePoster(me) is { } gate) return gate;

        var post = await _db.UrgentPartnerPosts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null) return NotFound();
        if (post.UserProfileId != me!.Id) return Forbid();
        if (post.CancelledAt is not null) return NoContent();

        post.CancelledAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        _homeCache.InvalidateUrgent();
        return NoContent();
    }

    private static ActionResult? GatePoster(UserProfile? me)
    {
        if (me is null) return new BadRequestObjectResult(new { message = "Complete your profile first." });
        if (!me.IsActive || me.DeletedAt is not null)
            return new BadRequestObjectResult(new { message = "Your account is inactive." });
        if (me.IsAdmin)
            return new BadRequestObjectResult(new { message = "Staff accounts cannot post on the board." });
        return null;
    }

    private static object Map(UrgentPartnerPost p, Guid myId)
    {
        var city = p.CityLocation;
        var country = city?.Parent;
        return new
        {
            p.Id,
            p.UserProfileId,
            DisplayName = p.UserProfile?.DisplayName ?? "",
            Country = country is null
                ? null
                : new { country.Id, country.NameEn, country.NameTr },
            City = city is null
                ? null
                : new { city.Id, city.NameEn, city.NameTr },
            p.PlayAt,
            p.CreatedAt,
            p.ExpiresAt,
            IsMine = p.UserProfileId == myId
        };
    }
}

public record UrgentPostCreateDto(Guid CityLocationId, DateTimeOffset PlayAt);
