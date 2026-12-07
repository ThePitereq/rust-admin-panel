using System.Security.Claims;
using System.Security.Cryptography;
using AspNet.Security.OpenId.Steam;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using RustAdminPanel.Api.Auth;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/auth/steam")]
[AllowAnonymous]
public class SteamAuthController(IConfiguration config, JwtTokenService tokens, IMemoryCache cache) : ControllerBase
{
    public const string ExternalScheme = "External";

    private const string SteamIdPrefix = "https://steamcommunity.com/openid/id/";
    private const string CodeCachePrefix = "steam-code:";
    private static readonly TimeSpan codeLifetime = TimeSpan.FromSeconds(60);

    private const long MinSteamId = 76561197960265729;
    private const long MaxSteamId = 76561202255233023;
    
    [HttpGet("login")]
    [EnableRateLimiting("login")]
    public IActionResult Login()
    {
        AuthenticationProperties props = new() { RedirectUri = Url.Action(nameof(Callback)) };
        return Challenge(props, SteamAuthenticationDefaults.AuthenticationScheme);
    }
    
    [HttpGet("callback")]
    public async Task<IActionResult> Callback(IAccountService account)
    {
        string frontend = config["Frontend:BaseUrl"]!.TrimEnd('/');
        AuthenticateResult result = await HttpContext.AuthenticateAsync(ExternalScheme);
        await HttpContext.SignOutAsync(ExternalScheme);
        if (!result.Succeeded || !TryGetSteamId(result.Principal, out long steamId))
            return Redirect($"{frontend}/login?error=steam");
        AccountRole role = IsAdmin(steamId) ? AccountRole.Admin : AccountRole.Player;
        await account.SignInAsync(steamId, role, HttpContext.RequestAborted);
        string code = CreateCode();
        cache.Set(CodeCachePrefix + code, new PendingLogin(steamId, role.ToString()), codeLifetime);
        return Redirect($"{frontend}/auth/callback?code={Uri.EscapeDataString(code)}");
    }
    
    [HttpPost("exchange")]
    [EnableRateLimiting("login")]
    public IActionResult Exchange(SteamExchangeRequest request)
    {
        string key = CodeCachePrefix + request.Code;
        if (!cache.TryGetValue(key, out PendingLogin? pending) || pending is null)
            return Unauthorized();
        cache.Remove(key);
        (string token, DateTime expiresAt) = tokens.CreateToken(pending.SteamId, pending.Role);
        return Ok(new SteamLoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            SteamId = pending.SteamId.ToString(),
            Role = pending.Role
        });
    }

    private bool IsAdmin(long steamId)
    {
        string[] admins = config.GetSection("Admin:SteamIds").Get<string[]>() ?? [];
        return admins.Contains(steamId.ToString());
    }

    private static bool TryGetSteamId(ClaimsPrincipal? principal, out long steamId)
    {
        steamId = 0;
        string? claim = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (claim is null || !claim.StartsWith(SteamIdPrefix, StringComparison.Ordinal)) return false;
        return long.TryParse(claim.AsSpan(SteamIdPrefix.Length), out steamId) && steamId is >= MinSteamId and <= MaxSteamId;
    }

    private static string CreateCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private sealed record PendingLogin(long SteamId, string Role);
}