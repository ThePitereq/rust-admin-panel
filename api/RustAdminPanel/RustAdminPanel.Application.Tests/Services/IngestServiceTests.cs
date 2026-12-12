using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Tests.Support;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;
using RustAdminPanel.Infrastructure.Services;

namespace RustAdminPanel.Application.Tests.Services;

[Collection("Postgres")]
public class IngestServiceTests(PostgresFixture fixture)
{
    private const long SteamId = 76561197960265729;
    
    private static readonly DateTime todayDateTime = DateTime.UtcNow.Date;

    private static DateTime Utc(int hour, int minute = 0) => new(todayDateTime.Year, todayDateTime.Month, todayDateTime.Day, hour, minute, 0, DateTimeKind.Utc);

    private static IngestEventDto Event(string type, DateTime at, long steamId = SteamId, string name = "ThePitereq", string? dataJson = null) => new()
    {
        WipeId = 0, //Testing Value
        SteamId = steamId,
        DisplayName = name,
        Type = type,
        OccurredAt = at,
        Data = dataJson is null ? null : JsonSerializer.Deserialize<JsonElement>(dataJson)
    };

    [Fact]
    public async Task IngestEvents_NewPlayer_CreatesPlayerAndEvent()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        IngestService sut = new(db);
        int accepted = await sut.IngestEventsAsync(new() { Events = [ Event("Connected", Utc(14)) ] }, CancellationToken.None);
        accepted.Should().Be(1);
        await using AppDbContext verify = testDb.CreateContext();
        Player player = await verify.Players.SingleAsync();
        player.SteamId.Should().Be(SteamId);
        player.DisplayName.Should().Be("ThePitereq");
        player.FirstSeen.Should().Be(Utc(14));
        player.LastSeen.Should().Be(Utc(14));
        PlayerEvent ev = await verify.PlayerEvents.SingleAsync();
        ev.PlayerId.Should().Be(player.Id);
        ev.Type.Should().Be(PlayerEventType.Connected);
    }

    [Fact]
    public async Task IngestEvents_ExistingPlayer_UpdatesNameAndLastSeen_WithoutDuplicates()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using (AppDbContext db = testDb.CreateContext())
            await new IngestService(db).IngestEventsAsync(new() { Events = [ Event("Connected", Utc(10), name: "OldName") ] }, CancellationToken.None);
        await using (AppDbContext db = testDb.CreateContext())
            await new IngestService(db).IngestEventsAsync(new() { Events = [ Event("Kill", Utc(12), name: "NewName") ] }, CancellationToken.None);
        await using AppDbContext verify = testDb.CreateContext();
        Player player = await verify.Players.SingleAsync();
        player.DisplayName.Should().Be("NewName");
        player.FirstSeen.Should().Be(Utc(10));
        player.LastSeen.Should().Be(Utc(12));
        (await verify.PlayerEvents.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task IngestEvents_OlderEvent_DoesNotMoveLastSeenBackwards()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        await new IngestService(db).IngestEventsAsync(new() { Events = [ Event("Kill", Utc(15)), Event("Connected", Utc(9)) ] }, CancellationToken.None);
        await using AppDbContext verify = testDb.CreateContext();
        Player player = await verify.Players.SingleAsync();
        player.LastSeen.Should().Be(Utc(15));
    }

    [Fact]
    public async Task IngestEvents_ManyEventsOfSamePlayerInOneBatch_CreatesSinglePlayer()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        await new IngestService(db).IngestEventsAsync(new() { Events = [ Event("Connected", Utc(10)), Event("Kill", Utc(11)), Event("Death", Utc(12)) ] }, CancellationToken.None);
        await using AppDbContext verify = testDb.CreateContext();
        (await verify.Players.CountAsync()).Should().Be(1);
        (await verify.PlayerEvents.CountAsync()).Should().Be(3);
    }

    [Theory]
    [InlineData("kill", PlayerEventType.Kill)]
    [InlineData("KILL", PlayerEventType.Kill)]
    [InlineData("SomethingNew", PlayerEventType.Other)]
    public async Task IngestEvents_MapsTypeIgnoringCase_AndUnknownBecomesOther(string type, PlayerEventType expected)
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        await new IngestService(db).IngestEventsAsync(new() { Events = [ Event(type, Utc(10)) ] }, CancellationToken.None);
        await using AppDbContext verify = testDb.CreateContext();
        (await verify.PlayerEvents.SingleAsync()).Type.Should().Be(expected);
    }

    [Fact]
    public async Task IngestEvents_StoresDataJson_AndDefaultsToEmptyObject()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        await new IngestService(db).IngestEventsAsync(new() {
            Events = [ Event("Kill", Utc(10), dataJson: """{"weapon":"rifle.ak","distance":42.5}"""), Event("Connected", Utc(11)) ]
        }, CancellationToken.None);
        await using AppDbContext verify = testDb.CreateContext();
        List<PlayerEvent> events = await verify.PlayerEvents.OrderBy(e => e.OccurredAt).ToListAsync();
        JsonElement kill = JsonDocument.Parse(events[0].Data).RootElement;
        kill.GetProperty("weapon").GetString().Should().Be("rifle.ak");
        kill.GetProperty("distance").GetDouble().Should().Be(42.5);
        JsonDocument.Parse(events[1].Data).RootElement.EnumerateObject().Should().BeEmpty();
    }

    [Fact]
    public async Task IngestInventory_NewPlayer_CreatesPlayerSnapshotAndItems()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        await using AppDbContext db = testDb.CreateContext();
        await new IngestService(db).IngestInventoryAsync(new() {
            WipeId = 0,
            SteamId = SteamId,
            DisplayName = "ThePitereq",
            CapturedAt = Utc(14),
            Items = [
                new() { ItemShortname = "rifle.ak", Amount = 1, Slot = 0, ItemSkin = 12345 },
                new() { ItemShortname = "ammo.rifle", Amount = 120, Slot = 1 }
            ]
        }, CancellationToken.None);

        await using AppDbContext verify = testDb.CreateContext();
        (await verify.Players.CountAsync()).Should().Be(1);
        InventorySnapshot snapshot = await verify.InventorySnapshots.Include(s => s.Items).SingleAsync();
        snapshot.CapturedAt.Should().Be(Utc(14));
        snapshot.Items.Should().HaveCount(2);
        snapshot.Items.Should().Contain(i => i.ItemShortname == "rifle.ak" && i.ItemSkin == 12345 && i.Slot == 0);
        snapshot.Items.Should().Contain(i => i.ItemShortname == "ammo.rifle" && i.Amount == 120);
    }

    [Fact]
    public async Task IngestInventory_KeepsOnlyTheNewestSnapshotPerWipe()
    {
        TestDatabase testDb = await fixture.CreateDatabaseAsync();
        async Task Send(long wipeId, DateTime at, string item)
        {
            await using AppDbContext db = testDb.CreateContext();
            await new IngestService(db).IngestInventoryAsync(new() { WipeId = wipeId, SteamId = SteamId, DisplayName = "ThePitereq", CapturedAt = at, Items = [ new() { ItemShortname = item, Amount = 1, Slot = 0 } ] }, CancellationToken.None);
        }
        await Send(1, Utc(10), "stone");
        await Send(1, Utc(12), "wood");
        await Send(1, Utc(11), "cloth");
        await Send(2, Utc(13), "scrap");

        await using AppDbContext verify = testDb.CreateContext();
        List<InventorySnapshot> snapshots = await verify.InventorySnapshots.Include(s => s.Items).OrderBy(s => s.WipeId).ToListAsync();
        snapshots.Select(s => s.Items.Single().ItemShortname).Should().Equal("wood", "scrap");
        (await verify.InventoryItems.CountAsync()).Should().Be(2);
    }
}
