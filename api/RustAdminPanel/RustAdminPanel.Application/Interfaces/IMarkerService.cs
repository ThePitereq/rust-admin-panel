using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IMarkerService
{
    Task UpsertAsync(IngestMarkersRequest request, CancellationToken ct);

    Task RemoveAsync(RemoveMarkersRequest request, CancellationToken ct);
    
    Task<List<MarkerDto>> GetVisibleAsync(bool isAdmin, long? viewerSteamId, CancellationToken ct);
}
