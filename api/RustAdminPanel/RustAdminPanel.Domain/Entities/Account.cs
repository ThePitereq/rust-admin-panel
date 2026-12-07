using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Domain.Entities;

public class Account
{
    public Guid Id { get; set; }
    public long SteamId { get; set; }
    public AccountRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastLoginAt { get; set; }
    public bool HideOnMap { get; set; }
}