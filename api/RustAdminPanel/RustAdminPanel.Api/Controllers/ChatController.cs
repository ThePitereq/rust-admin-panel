using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController(IChatService chat) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [OutputCache(PolicyName = "live")]
    public async Task<ActionResult<List<ChatEntryDto>>> Get(CancellationToken ct) => Ok(await chat.GetRecentAsync(ct));

    [HttpPost]
    [EnableRateLimiting("chat")]
    public async Task<IActionResult> Send(SendChatRequest request, CancellationToken ct)
    {
        string? subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(subject, out long steamId)) return Unauthorized();
        return await chat.SendFromWebAsync(steamId, request.Text, ct) ? Ok() : BadRequest(new { error = "You can write only after you have played on the server." });
    }
}
