using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class PlayerService(AppDbContext db, IAssetService? assets = null, ISkinCatalogService? skins = null) : IPlayerService
{
    public async Task<ServerPlayersDto> GetServerPlayersAsync(bool includeSleepers, CancellationToken ct)
    {
        ServerPlayersDto result = new() { Sleepers = includeSleepers ? [] : null };
        long? wipeId = await db.Wipes.OrderByDescending(w => w.StartedAt).Select(w => (long?)w.WipeId).FirstOrDefaultAsync(ct);
        if (wipeId is null) 
			return result;
        DateTime now = DateTime.UtcNow;
        var markers = await db.MapMarkers.AsNoTracking().Where(m => m.WipeId == wipeId && (m.ExpiresAt == null || m.ExpiresAt > now)).Where(m => m.Type == MarkerType.Player || (includeSleepers && m.Type == MarkerType.Sleeper)).Select(m => new { m.Type, m.Key, m.Label }).ToListAsync(ct);
        List<long> steamIds = markers.Select(m => long.TryParse(m.Key, out long id) ? id : 0).Where(id => id > 0).ToList();
        var known = await db.Players.AsNoTracking().Where(p => steamIds.Contains(p.SteamId)).Select(p => new { p.SteamId, p.AvatarHash }).ToDictionaryAsync(p => p.SteamId.ToString(), ct);
        List<long> sleeperIds = markers.Where(m => m.Type == MarkerType.Sleeper).Select(m => long.TryParse(m.Key, out long id) ? id : 0).ToList();
        Dictionary<string, DateTime> lastOnline = sleeperIds.Count == 0 ? [] : await db.PlayerEvents.AsNoTracking().Where(e => e.Type == PlayerEventType.Disconnected && sleeperIds.Contains(e.Player.SteamId)).GroupBy(e => e.Player.SteamId).Select(g => new { SteamId = g.Key, At = g.Max(e => e.OccurredAt) }).ToDictionaryAsync(g => g.SteamId.ToString(), g => g.At, ct);
        foreach (var marker in markers)
        {
            known.TryGetValue(marker.Key, out var player);
            ServerPlayerDto dto = new()
            {
                SteamId = marker.Key,
                Name = marker.Label,
                AvatarUrl = player?.AvatarHash is { } hash && assets?.Get(AssetKind.Avatar, hash) is not null ? $"/api/assets/avatar/{hash}" : null,
                LastOnline = lastOnline.TryGetValue(marker.Key, out DateTime seen) && marker.Type == MarkerType.Sleeper ? seen : null,
            };
            if (marker.Type == MarkerType.Player) result.Online.Add(dto);
            else result.Sleepers!.Add(dto);
        }
        result.Online = result.Online.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        result.Sleepers = result.Sleepers?.OrderByDescending(p => p.LastOnline ?? DateTime.MinValue).ToList();
        return result;
    }

    public async Task<InventoryDto?> GetCurrentInventoryAsync(long steamId, CancellationToken ct)
    {
        long? wipeId = await db.Wipes.OrderByDescending(w => w.StartedAt).Select(w => (long?)w.WipeId).FirstOrDefaultAsync(ct);
        if (wipeId is null) return null;
        InventorySnapshot? snapshot = await db.InventorySnapshots.AsNoTracking().Include(s => s.Items).Where(s => s.Player.SteamId == steamId && s.WipeId == wipeId).OrderByDescending(s => s.CapturedAt).FirstOrDefaultAsync(ct);
        return snapshot is null ? null : await ToDtoAsync(snapshot, ct);
    }

    private async Task<InventoryDto> ToDtoAsync(InventorySnapshot snapshot, CancellationToken ct)
    {
        List<long> skinIds = snapshot.Items.Where(i => i.ItemSkin > 0).Select(i => i.ItemSkin).Distinct().ToList();
        skins?.Refresh(skinIds);
        Dictionary<long, string> titles = await db.SkinInfos.AsNoTracking().Where(s => skinIds.Contains(s.SkinId) && s.Title != string.Empty).ToDictionaryAsync(s => s.SkinId, s => s.Title, ct);
        return new()
        {
            CapturedAt = snapshot.CapturedAt,
            WipeId = snapshot.WipeId,
            Items = snapshot.Items.OrderBy(i => i.Slot).Select(i => new InventoryItemDto
            {
                ItemShortname = i.ItemShortname,
                Amount = i.Amount,
                Slot = i.Slot,
                ItemSkin = i.ItemSkin,
                SkinTitle = titles.GetValueOrDefault(i.ItemSkin),
                SkinIconUrl = i.ItemSkin > 0 && assets?.Get(AssetKind.ItemSkin, i.ItemSkin.ToString(System.Globalization.CultureInfo.InvariantCulture)) is not null ? $"/api/assets/itemskin/{i.ItemSkin}" : null,
                ItemDisplayName = i.ItemDisplayName,
                ItemText = i.ItemText
            }).ToList()
        };
    }
}
