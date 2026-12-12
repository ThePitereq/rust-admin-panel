using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/map")]
public class MapController(IMapService maps, IMarkerService markers, IPlayerService players) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [OutputCache(PolicyName = "live")]
    public async Task<ActionResult<MapInfoDto>> Get(CancellationToken ct)
    {
        MapInfoDto? map = await maps.GetCurrentAsync(ct);
        return map is null ? NotFound() : Ok(map);
    }

    [HttpGet("markers")]
    [AllowAnonymous]
    [OutputCache(PolicyName = "live")]
    public async Task<ActionResult<List<MarkerDto>>> Markers([FromQuery] bool adminMode = true, CancellationToken ct = default) => Ok(await markers.GetVisibleAsync(adminMode && User.IsInRole(nameof(AccountRole.Admin)), ViewerSteamId(), ct));

    [HttpGet("players")]
    [AllowAnonymous]
    [OutputCache(PolicyName = "live")]
    public async Task<ActionResult<ServerPlayersDto>> Players([FromQuery] bool adminMode = true, CancellationToken ct = default) => Ok(await players.GetServerPlayersAsync(adminMode && User.IsInRole(nameof(AccountRole.Admin)), ct));

    [HttpGet("players/{steamId:long}/inventory")]
    [Authorize]
    public async Task<ActionResult<InventoryDto>> Inventory(long steamId, CancellationToken ct)
    {
        if (!User.IsInRole(nameof(AccountRole.Admin)) && ViewerSteamId() != steamId) 
			return Forbid();
        InventoryDto? inventory = await players.GetCurrentInventoryAsync(steamId, ct);
        return inventory is null ? NotFound() : Ok(inventory);
    }

    private long? ViewerSteamId() => long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out long id) ? id : null;
}
