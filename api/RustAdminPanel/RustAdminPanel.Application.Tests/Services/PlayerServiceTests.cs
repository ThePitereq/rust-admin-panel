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
    public async Task GetPlayers_ReturnsPagedResult_OrderedByLastSeenDescending()
    {
        Player[] players = Enumerable.Range(1, 25).Select(i => NewPlayer(SteamId + i, $"Player{i:00}", baseTime.AddMinutes(i))).ToArray();
        await using AppDbContext db = await ArrangeAsync(players);
        PagedResult<PlayerListItemDto> page2 = await new PlayerService(db).GetPlayersAsync(null, page: 2, pageSize: 10, CancellationToken.None);
        page2.TotalCount.Should().Be(25);
        page2.TotalPages.Should().Be(3);
        page2.Page.Should().Be(2);
        page2.Items.Should().HaveCount(10);
        page2.Items.First().DisplayName.Should().Be("Player15");
        page2.Items.Last().DisplayName.Should().Be("Player06");
    }

    [Fact]
    public async Task GetPlayers_PageSizeAbove100_IsClampedTo100()
    {
        await using AppDbContext db = await ArrangeAsync(NewPlayer(SteamId, "ThePitereq", baseTime));
        PagedResult<PlayerListItemDto> result = await new PlayerService(db).GetPlayersAsync(null, 1, 1000, CancellationToken.None);
        result.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task GetPlayers_InvalidPage_FallsBackToFirstPage()
    {
        await using AppDbContext db = await ArrangeAsync(NewPlayer(SteamId, "ThePitereq", baseTime));
        PagedResult<PlayerListItemDto> result = await new PlayerService(db).GetPlayersAsync(null, -5, 20, CancellationToken.None);
        result.Page.Should().Be(1);
        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetPlayers_SearchByName_IsCaseInsensitiveAndMatchesFragments()
    {
        await using AppDbContext db = await ArrangeAsync(NewPlayer(SteamId + 1, "Robert_23", baseTime), NewPlayer(SteamId + 2, "Robert_643", baseTime.AddMinutes(1)), NewPlayer(SteamId + 3, "ThePitereq", baseTime.AddMinutes(2)));
        PagedResult<PlayerListItemDto> result = await new PlayerService(db).GetPlayersAsync("ROBERT", 1, 20, CancellationToken.None);
        result.Items.Select(p => p.DisplayName).Should().BeEquivalentTo("Robert_23", "Robert_643");
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetPlayers_SearchBySteamId_FindsThatPlayer_AndReturnsSteamIdAsString()
    {
        await using AppDbContext db = await ArrangeAsync(NewPlayer(SteamId, "Kuba", baseTime), NewPlayer(SteamId + 1, "ThePitereq", baseTime));
        string steamString = (SteamId + 1).ToString();
        PagedResult<PlayerListItemDto> result = await new PlayerService(db).GetPlayersAsync(steamString, 1, 20, CancellationToken.None);
        result.Items.Should().ContainSingle();
        result.Items[0].DisplayName.Should().Be("ThePitereq");
        result.Items[0].SteamId.Should().Be(steamString);
    }

    [Fact]
    public async Task GetPlayer_UnknownId_ReturnsNull()
    {
        await using AppDbContext db = await ArrangeAsync();
        (await new PlayerService(db).GetPlayerAsync(Guid.NewGuid(), CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task GetPlayer_ReturnsLast50Events_NewestFirst_WithJsonData()
    {
        Player player = NewPlayer(SteamId, "ThePitereq", baseTime);
        await using AppDbContext db = await ArrangeAsync(player);
        for (int i = 0; i < 67; i++)
        {
            db.PlayerEvents.Add(new PlayerEvent
            {
                WipeId = 0,
                Id = Guid.CreateVersion7(),
                PlayerId = player.Id,
                Type = PlayerEventType.Kill,
                Data = $$"""{"n":{{i}}}""",
                OccurredAt = baseTime.AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();
        PlayerDetailsDto? details = await new PlayerService(db).GetPlayerAsync(player.Id, CancellationToken.None);
        details.Should().NotBeNull();
        details!.SteamId.Should().Be(SteamId.ToString());
        details.RecentEvents.Should().HaveCount(50);
        details.RecentEvents.First().Data.GetProperty("n").GetInt32().Should().Be(66);
        details.RecentEvents.Last().Data.GetProperty("n").GetInt32().Should().Be(17);
        details.RecentEvents.First().Type.Should().Be("Kill");
    }

    [Fact]
    public async Task GetLatestInventory_ReturnsNewestSnapshot_WithItemsOrderedBySlot()
    {
        Player player = NewPlayer(SteamId, "ThePitereq", baseTime);
        await using AppDbContext db = await ArrangeAsync(player);
        db.InventorySnapshots.Add(new InventorySnapshot {
            Id = Guid.CreateVersion7(), PlayerId = player.Id, CapturedAt = baseTime.AddHours(-2),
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
        InventoryDto? inventory = await new PlayerService(db).GetLatestInventoryAsync(player.Id, CancellationToken.None);
        inventory.Should().NotBeNull();
        inventory!.CapturedAt.Should().Be(baseTime);
        inventory.Items.Select(i => i.ItemShortname).Should().Equal("rifle.ak", "ammo.rifle");
    }

    [Fact]
    public async Task GetLatestInventory_PlayerWithoutSnapshots_ReturnsNull()
    {
        Player player = NewPlayer(SteamId, "ThePitereq", baseTime);
        await using AppDbContext db = await ArrangeAsync(player);
        (await new PlayerService(db).GetLatestInventoryAsync(player.Id, CancellationToken.None)).Should().BeNull();
    }
}
