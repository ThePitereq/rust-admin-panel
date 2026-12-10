using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/map")]
[AllowAnonymous]
public class MapController(IMapService maps, IMarkerService markers) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MapInfoDto>> Get(CancellationToken ct)
    {
        MapInfoDto? map = await maps.GetCurrentAsync(ct);
        return map is null ? NotFound() : Ok(map);
    }

    [HttpGet("markers")]
    public async Task<ActionResult<List<MarkerDto>>> Markers(CancellationToken ct)
    {
        long? steamId = long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out long id) ? id : null;
        return Ok(await markers.GetVisibleAsync(User.IsInRole(nameof(AccountRole.Admin)), steamId, ct));
    }
}
