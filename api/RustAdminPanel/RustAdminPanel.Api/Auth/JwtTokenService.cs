using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RustAdminPanel.Api.Auth;

public class JwtTokenService(IConfiguration config)
{
    public (string Token, DateTime ExpiresAt) CreateToken(string username) => InternalCreateToken(username, string.Empty);
    
    public (string Token, DateTime ExpiresAt) CreateToken(long steamId, string role) => InternalCreateToken(steamId.ToString(), role);
    
    private (string Token, DateTime ExpiresAt) InternalCreateToken(string usernameOrId, string role)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        int minutes = int.TryParse(config["Jwt:ExpiresMinutes"], out int m) ? m : 60;
        DateTime expires = DateTime.UtcNow.AddMinutes(minutes);
        var identity = !long.TryParse(usernameOrId, out long _) ? new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, usernameOrId), new Claim(ClaimTypes.Role, "Admin")]) : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, usernameOrId), new Claim(ClaimTypes.Role, role)]);
        SecurityTokenDescriptor descriptor = new()
        {
            Subject = identity,
            Expires = expires,
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        string token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expires);
    }
}
