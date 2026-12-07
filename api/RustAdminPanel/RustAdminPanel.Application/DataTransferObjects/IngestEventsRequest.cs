using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace RustAdminPanel.Application.DataTransferObjects;

public class IngestEventsRequest
{
    [Required, MinLength(1), MaxLength(500)]
    public List<IngestEventDto> Events { get; set; } = new();
}

public class IngestEventDto
{
    
    [Range(76561197960265729, 76561202255233023)]
    public long SteamId { get; set; }
    
    public long WipeId { get; set; }

    [Required, MaxLength(64)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, MaxLength(32)]
    public string Type { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public JsonElement? Data { get; set; }
}
