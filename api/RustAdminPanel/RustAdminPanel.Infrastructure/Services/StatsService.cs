using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class StatsService(AppDbContext db) : IStatsService
{
    public async Task<StatsOverviewDto> GetOverviewAsync(CancellationToken ct)
    {
        DateTime todayStart = DateTime.UtcNow.Date;
        DateTime dayAgo = DateTime.UtcNow.AddHours(-24);
        return new()
        {
            TotalPlayers = await db.Players.CountAsync(ct),
            ActivePlayersLast24h = await db.Players.CountAsync(p => p.LastSeen >= dayAgo, ct),
            TotalEvents = await db.PlayerEvents.CountAsync(ct),
            EventsToday = await db.PlayerEvents.CountAsync(e => e.OccurredAt >= todayStart, ct)
        };
    }
}
