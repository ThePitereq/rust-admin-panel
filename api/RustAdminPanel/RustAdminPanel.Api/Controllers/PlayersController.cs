using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/players")]
[Authorize]
public class PlayersController(IPlayerService players) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PlayerListItemDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await players.GetPlayersAsync(search, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlayerDetailsDto>> GetById(Guid id, CancellationToken ct)
    {
        PlayerDetailsDto? player = await players.GetPlayerAsync(id, ct);
        return player is null ? NotFound() : Ok(player);
    }

    [HttpGet("{id:guid}/inventory")]
    public async Task<ActionResult<InventoryDto>> GetInventory(Guid id, CancellationToken ct)
    {
        InventoryDto? inventory = await players.GetLatestInventoryAsync(id, ct);
        return inventory is null ? NotFound() : Ok(inventory);
    }
}
