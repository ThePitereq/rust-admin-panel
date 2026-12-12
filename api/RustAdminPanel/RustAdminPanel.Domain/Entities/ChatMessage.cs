namespace RustAdminPanel.Domain.Entities;

public class ChatMessage
{
    public Guid Id { get; set; }
    public long WipeId { get; set; }
    public long SteamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool FromWeb { get; set; }
    public DateTime? DeliveredAt { get; set; }
}
