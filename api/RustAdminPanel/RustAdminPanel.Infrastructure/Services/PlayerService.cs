using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class PlayerService(AppDbContext db, IAssetService? assets = null, ISkinCatalogService? skins = null) : IPlayerService
{
    private const int RecentEventsLimit = 50;
    private const int MaxPageSize = 100;

    public async Task<PagedResult<PlayerListItemDto>> GetPlayersAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        IQueryable<Player> query = db.Players.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            if (long.TryParse(term, out long steamId))
                query = query.Where(p => p.SteamId == steamId || EF.Functions.ILike(p.DisplayName, $"%{term}%"));
            else
                query = query.Where(p => EF.Functions.ILike(p.DisplayName, $"%{term}%"));
        }
        int total = await query.CountAsync(ct);
        List<Player> players = await query.OrderByDescending(p => p.LastSeen).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new()
        {
            Items = players.Select(p => new PlayerListItemDto
            {
                Id = p.Id,
                SteamId = p.SteamId.ToString(),
                DisplayName = p.DisplayName,
                FirstSeen = p.FirstSeen,
                LastSeen = p.LastSeen
            }).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PlayerDetailsDto?> GetPlayerAsync(Guid id, CancellationToken ct)
    {
        Player? player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (player is null) return null;
        List<PlayerEvent> events = await db.PlayerEvents.AsNoTracking().Where(e => e.PlayerId == id).OrderByDescending(e => e.OccurredAt).Take(RecentEventsLimit).ToListAsync(ct);
        return new()
        {
            Id = player.Id,
            SteamId = player.SteamId.ToString(),
            DisplayName = player.DisplayName,
            FirstSeen = player.FirstSeen,
            LastSeen = player.LastSeen,
            RecentEvents = events.Select(e => new PlayerEventDto
            {
                WipeId = e.WipeId,
                Id = e.Id,
                Type = e.Type.ToString(),
                OccurredAt = e.OccurredAt,
                Data = JsonSerializer.Deserialize<JsonElement>(e.Data)
            }).ToList()
        };
    }

    public async Task<InventoryDto?> GetLatestInventoryAsync(Guid id, CancellationToken ct)
    {
        InventorySnapshot? snapshot = await db.InventorySnapshots.AsNoTracking().Include(s => s.Items).Where(s => s.PlayerId == id).OrderByDescending(s => s.CapturedAt).FirstOrDefaultAsync(ct);
        return snapshot is null ? null : await ToDtoAsync(snapshot, ct);
    }

    public async Task<ServerPlayersDto> GetServerPlayersAsync(bool includeSleepers, CancellationToken ct)
    {
        ServerPlayersDto result = new() { Sleepers = includeSleepers ? [] : null };
        long? wipeId = await db.Wipes.OrderByDescending(w => w.StartedAt).Select(w => (long?)w.WipeId).FirstOrDefaultAsync(ct);
        if (wipeId is null) 
			return result;
        DateTime now = DateTime.UtcNow;
        var markers = await db.MapMarkers.AsNoTracking().Where(m => m.WipeId == wipeId && (m.ExpiresAt == null || m.ExpiresAt > now)).Where(m => m.Type == MarkerType.Player || (includeSleepers && m.Type == MarkerType.Sleeper)).Select(m => new { m.Type, m.Key, m.Label }).ToListAsync(ct);
        List<long> steamIds = markers.Select(m => long.TryParse(m.Key, out long id) ? id : 0).Where(id => id > 0).ToList();
        var known = await db.Players.AsNoTracking().Where(p => steamIds.Contains(p.SteamId))
            .Select(p => new
            {
                p.SteamId,
                p.AvatarHash,
                LastOnline = p.Events.Where(e => e.Type == PlayerEventType.Disconnected).Max(e => (DateTime?)e.OccurredAt),
            }).ToDictionaryAsync(p => p.SteamId.ToString(), ct);
        foreach (var marker in markers)
        {
            known.TryGetValue(marker.Key, out var player);
            ServerPlayerDto dto = new()
            {
                SteamId = marker.Key,
                Name = marker.Label,
                AvatarUrl = player?.AvatarHash is { } hash && assets?.Get(AssetKind.Avatar, hash) is not null ? $"/api/assets/avatar/{hash}" : null,
                LastOnline = marker.Type == MarkerType.Sleeper ? player?.LastOnline : null,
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
