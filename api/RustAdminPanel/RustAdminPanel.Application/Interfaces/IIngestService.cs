using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IIngestService
{
    Task<int> IngestEventsAsync(IngestEventsRequest request, CancellationToken ct);

    Task IngestInventoryAsync(IngestInventoryRequest request, CancellationToken ct);
    
    Task<int> IngestInventoriesAsync(IngestInventoriesRequest request, CancellationToken ct);
    
    Task IngestStatusAsync(IngestStatusRequest request, CancellationToken ct);
}
