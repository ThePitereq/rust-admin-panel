namespace RustAdminPanel.Application.DataTransferObjects;

public class SteamExchangeRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(64, MinimumLength = 64)]
    public string Code { get; set; } = string.Empty;
}

public class SteamLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string SteamId { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}