using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class IngestService(AppDbContext db, IAssetService? assets = null, ISkinCatalogService? skins = null) : IIngestService
{
    private static readonly SemaphoreSlim writeLock = new(1, 1);

    public async Task<int> IngestEventsAsync(IngestEventsRequest request, CancellationToken ct) => await LockedAsync(() => AddEventsAsync(request, ct), ct);

    public async Task<int> IngestInventoriesAsync(IngestInventoriesRequest request, CancellationToken ct) => await LockedAsync(() => SaveInventoriesAsync(request, ct), ct);

    public async Task IngestStatusAsync(IngestStatusRequest request, CancellationToken ct) => await LockedAsync(async () =>
    {
        await SaveStatusAsync(request, ct);
        return 0;
    }, ct);

    private static async Task<int> LockedAsync(Func<Task<int>> write, CancellationToken ct)
    {
        await writeLock.WaitAsync(ct);
        try { return await write(); }
        finally { writeLock.Release(); }
    }

    private async Task<int> AddEventsAsync(IngestEventsRequest request, CancellationToken ct)
    {
        List<long> steamIds = request.Events.Select(e => e.SteamId).Distinct().ToList();
        Dictionary<long, Player> players = await db.Players.Where(p => steamIds.Contains(p.SteamId)).ToDictionaryAsync(p => p.SteamId, ct);
        foreach (var dto in request.Events)
        {
            Player player = GetOrCreatePlayer(players, dto.SteamId, dto.DisplayName, dto.OccurredAt);
            db.PlayerEvents.Add(new()
            {
                WipeId = dto.WipeId,
                Id = Guid.CreateVersion7(),
                PlayerId = player.Id,
                Type = Enum.TryParse<PlayerEventType>(dto.Type, ignoreCase: true, out var type) ? type : PlayerEventType.Other,
                Data = dto.Data?.GetRawText() ?? "{}",
                OccurredAt = dto.OccurredAt
            });
        }
        await db.SaveChangesAsync(ct);
        return request.Events.Count;
    }
    
    private async Task<int> SaveInventoriesAsync(IngestInventoriesRequest request, CancellationToken ct)
    {
        List<long> steamIds = request.Inventories.Select(i => i.SteamId).Distinct().ToList();
        Dictionary<long, Player> players = await db.Players.Where(p => steamIds.Contains(p.SteamId)).ToDictionaryAsync(p => p.SteamId, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var inventory in request.Inventories.GroupBy(i => (i.SteamId, i.WipeId)).Select(g => g.MaxBy(i => i.CapturedAt)!))
        {
            IQueryable<InventorySnapshot> stored = db.InventorySnapshots.Where(s => s.Player.SteamId == inventory.SteamId && s.WipeId == inventory.WipeId);
            if (await stored.AnyAsync(s => s.CapturedAt > inventory.CapturedAt, ct)) continue;
            await stored.ExecuteDeleteAsync(ct);
            AddSnapshot(players, inventory);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        skins?.Refresh(request.Inventories.SelectMany(i => i.Items).Select(i => i.ItemSkin).Where(s => s > 0).Distinct().ToList());
        return request.Inventories.Count;
    }

    private async Task SaveStatusAsync(IngestStatusRequest request, CancellationToken ct)
    {
        await db.StatusSnapshots.Where(s => s.CapturedAt < request.CapturedAt.AddDays(-1)).ExecuteDeleteAsync(ct);
        db.StatusSnapshots.Add(new()
        {
            Id = Guid.CreateVersion7(),
            WipeId = request.WipeId,
            CapturedAt = request.CapturedAt,
            OnlineCount = request.OnlineCount,
            SleeperCount = request.SleeperCount,
            Fps = request.Fps,
        });
        Wipe? wipe = await db.Wipes.FindAsync([request.WipeId], ct);
        if (wipe is null)
        {
            wipe = new()
            {
                WipeId = request.WipeId,
                StartedAt = request.CapturedAt,
            };
            db.Wipes.Add(wipe);
        }
        wipe.MapSize = request.MapSize;
        wipe.MapSeed = request.MapSeed;
        wipe.MapUrl = request.MapUrl;
        await db.SaveChangesAsync(ct);
        if (assets is not null && request.MapUrl.Length > 0)
            assets.Request(AssetKind.Map, request.WipeId.ToString(CultureInfo.InvariantCulture), request.MapUrl);
    }

    public async Task IngestInventoryAsync(IngestInventoryRequest request, CancellationToken ct) => await IngestInventoriesAsync(new() { Inventories = [ request ] }, ct);
    
    private void AddSnapshot(Dictionary<long, Player> players, IngestInventoryRequest request)
    {
        Player player = GetOrCreatePlayer(players, request.SteamId, request.DisplayName, request.CapturedAt);
        db.InventorySnapshots.Add(new()
        {
            Id = Guid.CreateVersion7(),
            WipeId = request.WipeId,
            PlayerId = player.Id,
            CapturedAt = request.CapturedAt,
            Items = request.Items.Select(i => new InventoryItem
            {
                Id = Guid.CreateVersion7(),
                ItemShortname = i.ItemShortname,
                Amount = i.Amount,
                Slot = i.Slot,
                ItemSkin = i.ItemSkin,
                ItemDisplayName = i.ItemDisplayName,
                ItemText = i.ItemText
            }).ToList()
        });
    }

    private Player GetOrCreatePlayer(Dictionary<long, Player> cache, long steamId, string displayName, DateTime seenAt)
    {
        if (cache.TryGetValue(steamId, out var player))
        {
            player.DisplayName = displayName;
            if (seenAt > player.LastSeen) player.LastSeen = seenAt;
            return player;
        }
        player = new()
        {
            Id = Guid.CreateVersion7(),
            SteamId = steamId,
            DisplayName = displayName,
            FirstSeen = seenAt,
            LastSeen = seenAt
        };
        db.Players.Add(player);
        cache[steamId] = player;
        return player;
    }
}
