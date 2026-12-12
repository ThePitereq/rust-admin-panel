namespace RustAdminPanel.Application.DataTransferObjects;

public class AccountDto
{
    public string SteamId { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastLoginAt { get; set; }
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
}