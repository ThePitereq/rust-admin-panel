using System.ComponentModel.DataAnnotations;

namespace RustAdminPanel.Application.DataTransferObjects;

public class IngestStatusRequest
{
    [Range(1, long.MaxValue)]
    public long WipeId { get; set; }
    
    public DateTime CapturedAt { get; set; }
    public int MapSize { get; set; }
    public long MapSeed { get; set; }
    
    [MaxLength(256)]
    public string MapUrl { get; set; } = string.Empty;
    
    public int OnlineCount { get; set; }
    public int SleeperCount { get; set; }
    
    [Range(0, 10000)]
    public int Fps { get; set; }
}