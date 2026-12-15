using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorldSportPartners.Api.Services;

namespace WorldSportPartners.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatsController : ControllerBase
{
    private readonly HomeSnapshotCache _homeCache;

    public StatsController(HomeSnapshotCache homeCache) => _homeCache = homeCache;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        Response.Headers.CacheControl = "public, max-age=30";
        return Ok(await _homeCache.GetStatsAsync(ct));
    }
}
