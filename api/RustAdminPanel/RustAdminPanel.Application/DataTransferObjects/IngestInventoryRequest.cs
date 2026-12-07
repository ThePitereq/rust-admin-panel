using System.ComponentModel.DataAnnotations;

namespace RustAdminPanel.Application.DataTransferObjects;

public class IngestInventoriesRequest
{
    [Required, MinLength(1), MaxLength(50)]
    public List<IngestInventoryRequest> Inventories { get; set; } = new();
}

public class IngestInventoryRequest
{
    [Range(76561197960265729, 76561202255233023)]
    public long SteamId { get; set; }
    
    public long WipeId { get; set; }

    [Required, MaxLength(64)]
    public string DisplayName { get; set; } = string.Empty;

    public DateTime CapturedAt { get; set; }

    [Required, MaxLength(200)]
    public List<IngestInventoryItemDto> Items { get; set; } = new();
}

public class IngestInventoryItemDto
{
    [Required, MaxLength(64)]
    public string ItemShortname { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Amount { get; set; }

    [Range(0, 1000)]
    public int Slot { get; set; }

    public long ItemSkin { get; set; }

    [MaxLength(64)]
    public string ItemDisplayName { get; set; } = string.Empty;

    public string ItemText { get; set; } = string.Empty;
}
