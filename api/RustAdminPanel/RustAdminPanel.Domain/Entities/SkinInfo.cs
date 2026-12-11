namespace RustAdminPanel.Domain.Entities;

public class SkinInfo
{
    public long SkinId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
    public DateTime CheckedAt { get; set; }
}
