using FluentAssertions;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Tests.Support;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;
using RustAdminPanel.Infrastructure.Services;

namespace RustAdminPanel.Application.Tests.Services;

[Collection("Postgres")]
public class PlayerServiceTests(PostgresFixture fixture)
{
    private const long SteamId = 76561197960265729;
    private static readonly DateTime now = DateTime.UtcNow.Date;
    
    private static readonly DateTime baseTime = new(now.Year, now.Month, now.Day, 12, 0, 0, DateTimeKind.Utc);

    private static Player NewPlayer(long steamId, string name, DateTime lastSeen) => new()
    {
        Id = Guid.CreateVersion7(),
        SteamId = steamId,
        DisplayName = name,
        FirstSeen = lastSeen.AddDays(-1),
        LastSeen = lastSeen
    };

    private async Task<AppDbContext> ArrangeAsync(params Player[] players)
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        AppDbContext db = testDb.CreateContext();
        db.Players.AddRange(players);
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task GetCurrentInventory_ReturnsNewestSnapshot_WithItemsOrderedBySlot()
    {
        Player player = NewPlayer(SteamId, "ThePitereq", baseTime);
        await using AppDbContext db = await ArrangeAsync(player);
        db.Wipes.Add(new Wipe { WipeId = 0, StartedAt = baseTime });
        db.InventorySnapshots.Add(new InventorySnapshot {
            Id = Guid.CreateVersion7(), PlayerId = player.Id, CapturedAt = baseTime.AddHours(-2), WipeId = 0,
            Items = [ new InventoryItem { Id = Guid.CreateVersion7(), ItemShortname = "stone", Amount = 5, Slot = 0 } ]
        });
        db.InventorySnapshots.Add(new InventorySnapshot {
            Id = Guid.CreateVersion7(), PlayerId = player.Id, CapturedAt = baseTime, WipeId = 0,
            Items = [
                new InventoryItem { Id = Guid.CreateVersion7(), ItemShortname = "ammo.rifle", Amount = 120, Slot = 3 },
                new InventoryItem { Id = Guid.CreateVersion7(), ItemShortname = "rifle.ak", Amount = 1, Slot = 1 }
            ]
        });
        await db.SaveChangesAsync();
        InventoryDto? inventory = await new PlayerService(db).GetCurrentInventoryAsync(SteamId, CancellationToken.None);
        inventory.Should().NotBeNull();
        inventory!.CapturedAt.Should().Be(baseTime);
        inventory.Items.Select(i => i.ItemShortname).Should().Equal("rifle.ak", "ammo.rifle");
    }

    [Fact]
    public async Task GetCurrentInventory_PlayerWithoutSnapshots_ReturnsNull()
    {
        Player player = NewPlayer(SteamId, "ThePitereq", baseTime);
        await using AppDbContext db = await ArrangeAsync(player);
        (await new PlayerService(db).GetCurrentInventoryAsync(SteamId, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task GetServerPlayers_GivesLastOnlineToSleepersOnly_FreshestFirst()
    {
        Player online = NewPlayer(SteamId, "Online", baseTime), old = NewPlayer(SteamId + 1, "Old", baseTime), fresh = NewPlayer(SteamId + 2, "Fresh", baseTime);
        await using AppDbContext db = await ArrangeAsync(online, old, fresh);
        db.Wipes.Add(new Wipe { WipeId = 1, StartedAt = baseTime });
        foreach ((Player player, MarkerType type, int hour) in new[] { (online, MarkerType.Player, -1), (old, MarkerType.Sleeper, -5), (fresh, MarkerType.Sleeper, -2) })
        {
            db.MapMarkers.Add(new MapMarker { Type = type, Key = player.SteamId.ToString(), WipeId = 1, Label = player.DisplayName });
            db.PlayerEvents.Add(new PlayerEvent { Id = Guid.CreateVersion7(), PlayerId = player.Id, Type = PlayerEventType.Disconnected, OccurredAt = baseTime.AddHours(hour) });
        }
        await db.SaveChangesAsync();
        PlayerService sut = new(db);
        ServerPlayersDto admin = await sut.GetServerPlayersAsync(true, CancellationToken.None);
        admin.Online.Single().LastOnline.Should().BeNull();
        admin.Sleepers!.Select(p => p.Name).Should().Equal("Fresh", "Old");
        admin.Sleepers![0].LastOnline.Should().Be(baseTime.AddHours(-2));
        (await sut.GetServerPlayersAsync(false, CancellationToken.None)).Sleepers.Should().BeNull();
    }
}
