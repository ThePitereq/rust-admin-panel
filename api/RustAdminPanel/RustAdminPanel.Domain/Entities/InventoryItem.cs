namespace RustAdminPanel.Domain.Entities;

public class InventoryItem
{
    public Guid Id { get; set; }
    public Guid SnapshotId { get; set; }
    public InventorySnapshot Snapshot { get; set; } = null!;
    public string ItemShortname { get; set; } = string.Empty;
    public int Amount { get; set; }
    public int Slot { get; set; }
    public long ItemSkin { get; set; }
    public string ItemDisplayName { get; set; } = string.Empty;
    public string ItemText { get; set; } = string.Empty;
}
