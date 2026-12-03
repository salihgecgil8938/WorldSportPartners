using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;
using WorldSportPartners.Infrastructure.Services;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SessionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SessionsController(AppDbContext db) => _db = db;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private async Task<UserProfile?> MyProfile(CancellationToken ct)
    {
        var uid = UserId;
        if (uid is null) return null;
        return await _db.UserProfiles.FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);
    }

    [HttpGet]
    public async Task<ActionResult<object>> Mine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var q = _db.TrainingSessions.AsNoTracking()
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.FromUserProfile)
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.ToUserProfile)
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.Sport)
            .Include(s => s.Location)
            .Include(s => s.Ratings)
            .Where(s => s.PartnerRequest!.FromUserProfileId == me.Id || s.PartnerRequest.ToUserProfileId == me.Id)
            .OrderByDescending(s => s.SessionDate)
            .ThenByDescending(s => s.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(Paging.Result(items.Select(s => MapSession(s, me.Id)).ToList(), total, page, pageSize));
    }

    [HttpPost]
    public async Task<ActionResult<object>> Create([FromBody] CreateSessionDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var req = await _db.PartnerRequests.FirstOrDefaultAsync(r => r.Id == dto.PartnerRequestId, ct);
        if (req is null) return NotFound(new { message = "Partnership not found." });
        if (req.Status != PartnerRequestStatus.Accepted) return BadRequest(new { message = "Partnership must be accepted." });
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        var session = new TrainingSession
        {
            Id = Guid.NewGuid(),
            PartnerRequestId = req.Id,
            CreatedByProfileId = me.Id,
            SessionDate = dto.SessionDate,
            LocationId = dto.LocationId,
            VenueName = string.IsNullOrWhiteSpace(dto.VenueName) ? null : dto.VenueName.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        // Creator auto-confirms their side.
        if (me.Id == req.FromUserProfileId)
        {
            session.FromConfirmed = true;
            session.FromConfirmedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            session.ToConfirmed = true;
            session.ToConfirmedAt = DateTimeOffset.UtcNow;
        }

        _db.TrainingSessions.Add(session);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(session).Reference(s => s.PartnerRequest).Query()
            .Include(r => r.FromUserProfile).Include(r => r.ToUserProfile).Include(r => r.Sport).LoadAsync(ct);
        await _db.Entry(session).Reference(s => s.Location).LoadAsync(ct);
        await _db.Entry(session).Collection(s => s.Ratings).LoadAsync(ct);

        return Ok(MapSession(session, me.Id));
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<object>> Confirm(Guid id, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        var session = await _db.TrainingSessions
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.FromUserProfile)
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.ToUserProfile)
            .Include(s => s.PartnerRequest)!.ThenInclude(r => r!.Sport)
            .Include(s => s.Location)
            .Include(s => s.Ratings)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null) return NotFound();

        var req = session.PartnerRequest!;
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        if (me.Id == req.FromUserProfileId)
        {
            session.FromConfirmed = true;
            session.FromConfirmedAt ??= DateTimeOffset.UtcNow;
        }
        else
        {
            session.ToConfirmed = true;
            session.ToConfirmedAt ??= DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(MapSession(session, me.Id));
    }

    [HttpPost("{id:guid}/rate")]
    public async Task<ActionResult<object>> Rate(Guid id, [FromBody] RateDto dto, CancellationToken ct)
    {
        var me = await MyProfile(ct);
        if (me is null) return BadRequest(new { message = "Complete your profile first." });

        if (!RatingAggregator.IsValidScore(dto.Reliability)
            || !RatingAggregator.IsValidScore(dto.SkillMatch)
            || !RatingAggregator.IsValidScore(dto.Sportsmanship)
            || !RatingAggregator.IsValidScore(dto.Communication))
            return BadRequest(new { message = "Each score must be between 1 and 5." });

        var session = await _db.TrainingSessions
            .Include(s => s.PartnerRequest)
            .Include(s => s.Ratings)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (session is null) return NotFound();
        if (!session.IsFullyConfirmed)
            return BadRequest(new { message = "Both partners must confirm the session before rating." });

        var req = session.PartnerRequest!;
        if (req.FromUserProfileId != me.Id && req.ToUserProfileId != me.Id) return Forbid();

        var otherId = req.FromUserProfileId == me.Id ? req.ToUserProfileId : req.FromUserProfileId;
        if (session.Ratings.Any(r => r.FromUserProfileId == me.Id))
            return Conflict(new { message = "You already rated this session." });

        var rating = new PartnerRating
        {
            Id = Guid.NewGuid(),
            TrainingSessionId = session.Id,
            FromUserProfileId = me.Id,
            ToUserProfileId = otherId,
            Reliability = dto.Reliability,
            SkillMatch = dto.SkillMatch,
            Sportsmanship = dto.Sportsmanship,
            Communication = dto.Communication,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.PartnerRatings.Add(rating);
        await _db.SaveChangesAsync(ct);
        await RatingAggregator.RefreshProfileAsync(_db, otherId, ct);

        return Ok(new
        {
            rating.Id,
            rating.Reliability,
            rating.SkillMatch,
            rating.Sportsmanship,
            rating.Communication,
            Average = rating.SessionAverage,
            rating.Comment
        });
    }

    private static object MapSession(TrainingSession s, Guid meId)
    {
        var req = s.PartnerRequest!;
        var iAmFrom = req.FromUserProfileId == meId;
        var myConfirmed = iAmFrom ? s.FromConfirmed : s.ToConfirmed;
        var otherConfirmed = iAmFrom ? s.ToConfirmed : s.FromConfirmed;
        var alreadyRated = s.Ratings.Any(r => r.FromUserProfileId == meId);
        var other = iAmFrom ? req.ToUserProfile : req.FromUserProfile;

        return new
        {
            s.Id,
            s.PartnerRequestId,
            s.SessionDate,
            s.VenueName,
            s.LocationId,
            Location = s.Location is null ? null : new { s.Location.Id, s.Location.NameEn, s.Location.NameTr },
            Sport = req.Sport is null ? null : new { req.Sport.Id, req.Sport.Name },
            Partner = other is null ? null : new { other.Id, other.DisplayName, other.OverallRating, other.RatingCount },
            FullyConfirmed = s.IsFullyConfirmed,
            MyConfirmed = myConfirmed,
            OtherConfirmed = otherConfirmed,
            CanRate = s.IsFullyConfirmed && !alreadyRated,
            AlreadyRated = alreadyRated,
            s.CreatedAt
        };
    }
}

public record CreateSessionDto(Guid PartnerRequestId, DateOnly SessionDate, Guid? LocationId, string? VenueName);
public record RateDto(int Reliability, int SkillMatch, int Sportsmanship, int Communication, string? Comment);
