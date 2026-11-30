using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProfilesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProfilesController(AppDbContext db) => _db = db;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub");

    [HttpGet("me")]
    public async Task<ActionResult<object>> Me(CancellationToken ct)
    {
        var uid = UserId;
        if (string.IsNullOrEmpty(uid)) return Unauthorized();

        var profile = await _db.UserProfiles.AsNoTracking()
            .Include(p => p.SportProfiles)
            .Include(p => p.Location)
            .FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);

        if (profile is null) return NotFound(new { message = "Profile not found. Complete onboarding." });

        return Ok(Map(profile));
    }

    [HttpPut("me")]
    public async Task<ActionResult<object>> UpsertMe([FromBody] ProfileUpsertDto dto, CancellationToken ct)
    {
        var uid = UserId;
        if (string.IsNullOrEmpty(uid)) return Unauthorized();

        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? dto.Email ?? "";
        var profile = await _db.UserProfiles
            .Include(p => p.SportProfiles)
            .FirstOrDefaultAsync(p => p.IdentityUserId == uid, ct);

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

        profile.DisplayName = dto.DisplayName.Trim();
        profile.LocationId = dto.LocationId;
        if (!string.IsNullOrWhiteSpace(email)) profile.Email = email;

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

        await _db.Entry(profile).Reference(p => p.Location).LoadAsync(ct);
        return Ok(Map(profile));
    }

    private static object Map(UserProfile p) => new
    {
        p.Id,
        p.DisplayName,
        p.Email,
        p.LocationId,
        Location = p.Location is null ? null : new { p.Location.Id, p.Location.Code, p.Location.NameEn, p.Location.NameTr, p.Location.Level },
        SportProfiles = p.SportProfiles.Select(s => new { s.Id, s.SportId, s.Level, s.Club, s.Availability })
    };
}

public record ProfileUpsertDto(
    string DisplayName,
    Guid? LocationId,
    Guid? SportId,
    string? Level,
    string? Club,
    string? Availability,
    string? Email);
