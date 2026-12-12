using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class MarkerService(AppDbContext db, IAssetService? assets = null, ISteamAvatarService? avatars = null) : IMarkerService
{
    public async Task UpsertAsync(IngestMarkersRequest request, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        await db.MapMarkers.Where(m => m.ExpiresAt < now).ExecuteDeleteAsync(ct);
        Dictionary<(MarkerType, string), IngestMarkerDto> incoming = [];
        foreach (IngestMarkerDto dto in request.Markers) incoming[(dto.Type, dto.Key)] = dto;
        List<string> keys = incoming.Keys.Select(k => k.Item2).ToList();
        Dictionary<(MarkerType, string), MapMarker> existing = await db.MapMarkers.Where(m => keys.Contains(m.Key)).ToDictionaryAsync(m => (m.Type, m.Key), ct);
        foreach (((MarkerType type, string key), IngestMarkerDto dto) in incoming)
        {
            if (!existing.TryGetValue((type, key), out MapMarker? marker))
            {
                marker = new() { Type = type, Key = key };
                db.MapMarkers.Add(marker);
            }
            marker.WipeId = request.WipeId;
            marker.X = dto.X;
            marker.Z = dto.Z;
            marker.Label = dto.Label ?? string.Empty;
            marker.Owner = dto.Owner ?? string.Empty;
            marker.Details = JsonSerializer.Serialize(dto.Details ?? []);
            marker.SavedAt = request.SavedAt;
            marker.ExpiresAt = dto.LifetimeSeconds > 0 ? now.AddSeconds(dto.LifetimeSeconds) : null;
        }
        await db.SaveChangesAsync(ct);
        avatars?.Refresh(incoming.Keys.Select(k => SteamIdOf(k.Item1, k.Item2)).OfType<long>().ToList());
    }

    public async Task RemoveAsync(RemoveMarkersRequest request, CancellationToken ct)
    {
        foreach (IGrouping<MarkerType, MarkerKeyDto> group in request.Markers.GroupBy(m => m.Type))
        {
            MarkerType type = group.Key;
            List<string> keys = group.Select(m => m.Key).ToList();
            await db.MapMarkers.Where(m => m.Type == type && keys.Contains(m.Key)).ExecuteDeleteAsync(ct);
        }
    }

    public async Task<List<MarkerDto>> GetVisibleAsync(bool isAdmin, long? viewerSteamId, CancellationToken ct)
    {
        long? wipeId = await db.Wipes.OrderByDescending(w => w.StartedAt).Select(w => (long?)w.WipeId).FirstOrDefaultAsync(ct);
        if (wipeId is null) return [];
        DateTime now = DateTime.UtcNow;
        IQueryable<MapMarker> query = db.MapMarkers.AsNoTracking().Where(m => m.WipeId == wipeId && (m.ExpiresAt == null || m.ExpiresAt > now));
        if (!isAdmin)
        {
            string own = viewerSteamId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            query = query.Where(m => ((m.Type != MarkerType.Player && m.Type != MarkerType.Sleeper) || m.Key == own) && (m.Owner == string.Empty || m.Owner == own));
        }
        List<MapMarker> markers = await query.ToListAsync(ct);
        List<long> steamIds = markers.Select(m => SteamIdOf(m.Type, m.Key)).OfType<long>().ToList();
        Dictionary<long, string> avatarHashes = await db.Players.AsNoTracking().Where(p => steamIds.Contains(p.SteamId) && p.AvatarHash != null).ToDictionaryAsync(p => p.SteamId, p => p.AvatarHash!, ct);
        return markers.Select(m => new MarkerDto
        {
            AvatarUrl = SteamIdOf(m.Type, m.Key) is long id && avatarHashes.TryGetValue(id, out string? hash) && assets?.Get(AssetKind.Avatar, hash) is not null ? $"/api/assets/avatar/{hash}" : null,
            Type = m.Type,
            Key = m.Key,
            Owner = m.Owner,
            X = m.X,
            Z = m.Z,
            Label = m.Label,
            Details = JsonSerializer.Deserialize<Dictionary<string, string>>(m.Details) ?? [],
        }).ToList();
    }

    private static long? SteamIdOf(MarkerType type, string key) => type is MarkerType.Player or MarkerType.Sleeper && long.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out long id) ? id : null;
}
