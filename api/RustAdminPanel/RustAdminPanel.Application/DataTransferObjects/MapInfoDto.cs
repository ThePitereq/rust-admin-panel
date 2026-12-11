namespace RustAdminPanel.Application.DataTransferObjects;

public class MapInfoDto
{
    public string WipeId { get; set; } = string.Empty;
    public int MapSize { get; set; }
    public string? ImageUrl { get; set; }
    public ServerStatusDto? Status { get; set; }
}

public class ServerStatusDto
{
    public int OnlineCount { get; set; }
    public int SleeperCount { get; set; }
    public int Fps { get; set; }
}
