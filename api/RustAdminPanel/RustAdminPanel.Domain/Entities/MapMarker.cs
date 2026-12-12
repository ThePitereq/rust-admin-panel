using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Domain.Entities;

public class MapMarker
{
    public MarkerType Type { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public long WipeId { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Details { get; set; } = "{}";
    public DateTime SavedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
