namespace RustAdminPanel.Domain.Entities;

public class StatusSnapshot
{
    public Guid Id { get; set; }
    public long WipeId { get; set; }
    public DateTime CapturedAt { get; set; }
    public int OnlineCount { get; set; }
    public int SleeperCount { get; set; }
    public int Fps { get; set; }
}