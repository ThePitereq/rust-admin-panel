using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class MapService(AppDbContext db, IAssetService assets) : IMapService
{
    public async Task<MapInfoDto?> GetCurrentAsync(CancellationToken ct)
    {
        Wipe? wipe = await db.Wipes.AsNoTracking().OrderByDescending(w => w.StartedAt).FirstOrDefaultAsync(ct);
        if (wipe is null) return null;
        string key = wipe.WipeId.ToString(CultureInfo.InvariantCulture);
        return new()
        {
            WipeId = key,
            MapSize = wipe.MapSize,
            ImageUrl = assets.Get(AssetKind.Map, key) is null ? null : $"/api/assets/map/{key}",
        };
    }
}
