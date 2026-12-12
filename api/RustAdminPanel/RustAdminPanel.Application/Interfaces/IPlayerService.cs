using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IPlayerService
{
    Task<ServerPlayersDto> GetServerPlayersAsync(bool includeSleepers, CancellationToken ct);

    Task<InventoryDto?> GetCurrentInventoryAsync(long steamId, CancellationToken ct);
}
