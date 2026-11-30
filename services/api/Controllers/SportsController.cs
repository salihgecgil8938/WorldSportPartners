using Microsoft.AspNetCore.Mvc;
using WorldSportPartners.Application.Sports;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SportsController : ControllerBase
{
    private readonly ISportQueries _sportQueries;

    public SportsController(ISportQueries sportQueries)
    {
        _sportQueries = sportQueries;
    }

    /// <summary>
    /// Lists active sports. Skeleton: returns DB rows when available;
    /// falls back to seed placeholder (Table Tennis) if DB is empty/unavailable.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetActive(CancellationToken cancellationToken)
    {
        try
        {
            var sports = await _sportQueries.GetActiveSportsAsync(cancellationToken);
            if (sports.Count > 0)
            {
                return Ok(sports);
            }
        }
        catch
        {
            // DB may not be running during early skeleton development.
        }

        return Ok(SportSeed.GetSports());
    }
}
