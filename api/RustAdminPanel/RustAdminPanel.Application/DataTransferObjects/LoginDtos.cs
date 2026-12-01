using System.ComponentModel.DataAnnotations;

namespace RustAdminPanel.Application.DataTransferObjects;

public class LoginRequest
{
    [Required, MaxLength(64)]
    public string Username { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
