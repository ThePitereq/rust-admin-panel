using FluentAssertions;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Tests.Support;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;
using RustAdminPanel.Infrastructure.Services;

namespace RustAdminPanel.Application.Tests.Services;

[Collection("Postgres")]
public class StatsServiceTests(PostgresFixture fixture)
{
    private const long SteamId = 76561197960265729;
    
    [Fact]
    public async Task GetOverview_EmptyDatabase_ReturnsZeros()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        StatsOverviewDto stats = await new StatsService(db).GetOverviewAsync(CancellationToken.None);
        stats.TotalPlayers.Should().Be(0);
        stats.ActivePlayersLast24h.Should().Be(0);
        stats.TotalEvents.Should().Be(0);
        stats.EventsToday.Should().Be(0);
    }

    [Fact]
    public async Task GetOverview_CountsPlayersAndEventsCorrectly()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        DateTime now = DateTime.UtcNow;
        Player active = new() { Id = Guid.CreateVersion7(), SteamId = SteamId, DisplayName = "Active", FirstSeen = now.AddDays(-5), LastSeen = now.AddHours(-1) };
        Player inactive = new() { Id = Guid.CreateVersion7(), SteamId = SteamId + 1, DisplayName = "Inactive", FirstSeen = now.AddDays(-9), LastSeen = now.AddDays(-3) };
        db.Players.AddRange(active, inactive);
        DateTime todayStart = now.Date;
        db.PlayerEvents.AddRange(NewEvent(active, todayStart.AddSeconds(1)), NewEvent(active, todayStart.AddSeconds(2)), NewEvent(inactive, todayStart.AddSeconds(-1)));
        await db.SaveChangesAsync();
        StatsOverviewDto stats = await new StatsService(db).GetOverviewAsync(CancellationToken.None);
        stats.TotalPlayers.Should().Be(2);
        stats.ActivePlayersLast24h.Should().Be(1);
        stats.TotalEvents.Should().Be(3);
        stats.EventsToday.Should().Be(2);
    }

    private static PlayerEvent NewEvent(Player player, DateTime at) => new()
    {
        WipeId = 0,
        Id = Guid.CreateVersion7(),
        PlayerId = player.Id,
        Type = PlayerEventType.Kill,
        Data = "{}",
        OccurredAt = at
    };
}
