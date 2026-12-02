using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatsController : ControllerBase
{
    private readonly AppDbContext _db;

    public StatsController(AppDbContext db) => _db = db;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var athletes = await _db.UserProfiles.AsNoTracking().CountAsync(p => p.IsActive && !p.IsAdmin, ct);
        var countries = await _db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 0, ct);
        var cities = await _db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 1, ct);
        var districts = await _db.Locations.AsNoTracking().CountAsync(l => l.IsActive && l.Level == 2, ct);
        var sports = await _db.Sports.AsNoTracking().CountAsync(s => s.IsActive, ct);
        var partnerships = await _db.PartnerRequests.AsNoTracking()
            .CountAsync(r => r.Status == Domain.Enums.PartnerRequestStatus.Accepted, ct);

        return Ok(new
        {
            athletes,
            countries,
            cities,
            districts,
            sports,
            partnerships,
            region = "europe"
        });
    }
}
