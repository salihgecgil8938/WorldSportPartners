using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorldSportPartners.Api.Services;

namespace WorldSportPartners.Api.Controllers;

/// <summary>Single round-trip for the anonymous homepage.</summary>
[ApiController]
[Route("api/home")]
public class HomeController : ControllerBase
{
    private readonly HomeSnapshotCache _homeCache;

    public HomeController(HomeSnapshotCache homeCache) => _homeCache = homeCache;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<object>> Get([FromQuery] int take = 5, CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=30";
        return Ok(await _homeCache.GetHomeAsync(take, ct));
    }
}
