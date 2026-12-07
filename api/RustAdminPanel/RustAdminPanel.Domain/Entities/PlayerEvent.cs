using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Domain.Entities;

public class PlayerEvent
{
    public Guid Id { get; set; }
    public long WipeId { get; set; }
    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public PlayerEventType Type { get; set; }
    public string Data { get; set; } = "{}";
    public DateTime OccurredAt { get; set; }
}
