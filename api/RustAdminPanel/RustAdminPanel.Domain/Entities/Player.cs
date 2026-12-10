namespace RustAdminPanel.Domain.Entities;

public class Player
{
    public Guid Id { get; set; }
    public long SteamId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public string? AvatarHash { get; set; }
    public DateTime? AvatarCheckedAt { get; set; }

    public List<PlayerEvent> Events { get; set; } = new();
    public List<InventorySnapshot> InventorySnapshots { get; set; } = new();
}
