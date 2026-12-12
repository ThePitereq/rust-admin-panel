using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IPlayerService
{
    Task<PagedResult<PlayerListItemDto>> GetPlayersAsync(string? search, int page, int pageSize, CancellationToken ct);

    Task<PlayerDetailsDto?> GetPlayerAsync(Guid id, CancellationToken ct);

    Task<InventoryDto?> GetLatestInventoryAsync(Guid id, CancellationToken ct);

    Task<ServerPlayersDto> GetServerPlayersAsync(bool includeSleepers, CancellationToken ct);

    Task<InventoryDto?> GetCurrentInventoryAsync(long steamId, CancellationToken ct);
}
