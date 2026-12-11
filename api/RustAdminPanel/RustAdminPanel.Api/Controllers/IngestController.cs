using Microsoft.AspNetCore.Mvc;
using RustAdminPanel.Api.Auth;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/ingest")]
[ServiceFilter(typeof(ApiKeyAuthFilter))]
public class IngestController(IIngestService ingestService, IMarkerService markerService, IChatService chatService) : ControllerBase
{
    [HttpPost("events")]
    public async Task<IActionResult> Events(IngestEventsRequest request, CancellationToken ct)
    {
        int accepted = await ingestService.IngestEventsAsync(request, ct);
        return Ok(new { accepted });
    }

    [HttpPost("inventory")]
    public async Task<IActionResult> Inventory(IngestInventoryRequest request, CancellationToken ct)
    {
        await ingestService.IngestInventoryAsync(request, ct);
        return Ok();
    }

    [HttpPost("inventories")]
    public async Task<IActionResult> Inventory(IngestInventoriesRequest request, CancellationToken ct)
    {
        int accepted = await ingestService.IngestInventoriesAsync(request, ct);
        return Ok(new { accepted });
    }

    [HttpPost("status")]
    public async Task<IActionResult> Status(IngestStatusRequest request, CancellationToken ct)
    {
        await ingestService.IngestStatusAsync(request, ct);
        return Ok();
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat(IngestChatRequest request, CancellationToken ct)
    {
        await chatService.IngestAsync(request, ct);
        return Ok();
    }

    [HttpGet("chat/pending")]
    public async Task<IActionResult> PendingChat(CancellationToken ct) => Ok(new { messages = await chatService.TakePendingAsync(ct) });

    [HttpPost("markers")]
    public async Task<IActionResult> Markers(IngestMarkersRequest request, CancellationToken ct)
    {
        await markerService.UpsertAsync(request, ct);
        return Ok();
    }

    [HttpPost("markers/remove")]
    public async Task<IActionResult> RemoveMarkers(RemoveMarkersRequest request, CancellationToken ct)
    {
        await markerService.RemoveAsync(request, ct);
        return Ok();
    }
}
