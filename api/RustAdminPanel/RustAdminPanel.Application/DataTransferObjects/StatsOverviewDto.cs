namespace RustAdminPanel.Application.DataTransferObjects;

public class StatsOverviewDto
{
    public int TotalPlayers { get; set; }
    public int ActivePlayersLast24h { get; set; }
    public int TotalEvents { get; set; }
    public int EventsToday { get; set; }
}
