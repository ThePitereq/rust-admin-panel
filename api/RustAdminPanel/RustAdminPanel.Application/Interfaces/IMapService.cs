using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IMapService
{
    Task<MapInfoDto?> GetCurrentAsync(CancellationToken ct);
}
