using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/account")]
[Authorize]
public class AccountController(IAccountService accounts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AccountDto>> Get(CancellationToken ct)
    {
        if (!TryGetSteamId(out long steamId)) return Unauthorized();
        AccountDto? account = await accounts.GetAsync(steamId, ct);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        if (!TryGetSteamId(out long steamId)) return Unauthorized();
        return await accounts.DeleteAsync(steamId, ct) ? NoContent() : NotFound();
    }

    private bool TryGetSteamId(out long steamId) => long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out steamId);
}