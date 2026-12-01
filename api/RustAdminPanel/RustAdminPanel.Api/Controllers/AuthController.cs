using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RustAdminPanel.Api.Auth;
using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IConfiguration config, JwtTokenService tokens) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public IActionResult Login(LoginRequest request)
    {
        string? username = config["Admin:Username"];
        string? password = config["Admin:Password"];
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return StatusCode(StatusCodes.Status500InternalServerError);
        bool valid = FixedEquals(request.Username, username) & FixedEquals(request.Password, password);
        if (!valid) 
            return Unauthorized();
        (string token, DateTime expiresAt) = tokens.CreateToken(username);
        return Ok(new LoginResponse { Token = token, ExpiresAt = expiresAt });
    }

    private static bool FixedEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
