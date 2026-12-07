namespace RustAdminPanel.Domain.Entities;

public class InventorySnapshot
{
    public Guid Id { get; set; }
    public long WipeId { get; set; }
    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public DateTime CapturedAt { get; set; }
    public List<InventoryItem> Items { get; set; } = new();
}
