namespace RustAdminPanel.Domain.Entities;

public class Wipe
{
    public long WipeId { get; set; }
    public DateTime StartedAt { get; set; }
    public int MapSize { get; set; }
    public long MapSeed { get; set; }
    public string MapUrl { get; set; } = string.Empty;
}