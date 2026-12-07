using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize(Roles = "Admin")]
public class StatsController(IStatsService stats) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<ActionResult<StatsOverviewDto>> Overview(CancellationToken ct) => Ok(await stats.GetOverviewAsync(ct));
}
