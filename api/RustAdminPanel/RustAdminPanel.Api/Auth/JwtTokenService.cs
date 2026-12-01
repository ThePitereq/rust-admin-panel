using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RustAdminPanel.Api.Auth;

public class JwtTokenService(IConfiguration config)
{
    public (string Token, DateTime ExpiresAt) CreateToken(string username)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        int minutes = int.TryParse(config["Jwt:ExpiresMinutes"], out int m) ? m : 60;
        DateTime expires = DateTime.UtcNow.AddMinutes(minutes);
        SecurityTokenDescriptor descriptor = new()
        {
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, username)]),
            Expires = expires,
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        string token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expires);
    }
}
