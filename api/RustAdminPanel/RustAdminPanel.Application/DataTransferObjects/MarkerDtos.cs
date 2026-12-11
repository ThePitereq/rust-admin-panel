using System.ComponentModel.DataAnnotations;
using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Application.DataTransferObjects;

public class IngestMarkersRequest
{
    [Range(1, long.MaxValue)]
    public long WipeId { get; set; }

    public DateTime SavedAt { get; set; }

    [Required, MaxLength(500)]
    public List<IngestMarkerDto> Markers { get; set; } = [];
}

public class IngestMarkerDto
{
    [EnumDataType(typeof(MarkerType))]
    public MarkerType Type { get; set; }

    [Required, MaxLength(64)]
    public string Key { get; set; } = string.Empty;
    
    [MaxLength(64)]
    public string? Owner { get; set; } = string.Empty;

    public float X { get; set; }

    public float Z { get; set; }

    [MaxLength(64)]
    public string Label { get; set; } = string.Empty;

    [Range(0, 7 * 24 * 3600)]
    public int LifetimeSeconds { get; set; }

    [MaxLength(16)]
    public Dictionary<string, string>? Details { get; set; }
}

public class RemoveMarkersRequest
{
    [Required, MaxLength(500)]
    public List<MarkerKeyDto> Markers { get; set; } = [];
}

public class MarkerKeyDto
{
    [EnumDataType(typeof(MarkerType))]
    public MarkerType Type { get; set; }

    [Required, MaxLength(64)]
    public string Key { get; set; } = string.Empty;
}

public class MarkerDto
{
    public MarkerType Type { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public float X { get; set; }
    public float Z { get; set; }
    public string Label { get; set; } = string.Empty;
    public Dictionary<string, string> Details { get; set; } = [];
    public string? AvatarUrl { get; set; }
}
