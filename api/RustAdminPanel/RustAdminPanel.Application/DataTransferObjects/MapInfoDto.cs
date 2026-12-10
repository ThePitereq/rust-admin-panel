namespace RustAdminPanel.Application.DataTransferObjects;

public class MapInfoDto
{
    public string WipeId { get; set; } = string.Empty;
    public int MapSize { get; set; }
    public string? ImageUrl { get; set; }
}
