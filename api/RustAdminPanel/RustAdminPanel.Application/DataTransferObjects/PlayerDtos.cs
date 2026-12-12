using System.Text.Json;

namespace RustAdminPanel.Application.DataTransferObjects;

public class PlayerListItemDto
{
    public Guid Id { get; set; }
    public string SteamId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
}

public class PlayerDetailsDto
{
    public Guid Id { get; set; }
    public string SteamId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public List<PlayerEventDto> RecentEvents { get; set; } = new();
}

public class PlayerEventDto
{
    public Guid Id { get; set; }
    public long WipeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public JsonElement Data { get; set; }
}

public class InventoryDto
{
    public DateTime CapturedAt { get; set; }
    public long WipeId { get; set; }
    public List<InventoryItemDto> Items { get; set; } = new();
}

public class InventoryItemDto
{
    public string ItemShortname { get; set; } = string.Empty;
    public int Amount { get; set; }
    public int Slot { get; set; }
    public long ItemSkin { get; set; }
    public string? SkinTitle { get; set; }
    public string? SkinIconUrl { get; set; }
    public string ItemDisplayName { get; set; } = string.Empty;
    public string ItemText { get; set; } = string.Empty;
}

public class ServerPlayersDto
{
    public List<ServerPlayerDto> Online { get; set; } = [];
    public List<ServerPlayerDto>? Sleepers { get; set; }
}

public class ServerPlayerDto
{
    public string SteamId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DateTime? LastOnline { get; set; }
}
