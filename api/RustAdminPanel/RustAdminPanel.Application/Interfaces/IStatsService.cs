using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IStatsService
{
    Task<StatsOverviewDto> GetOverviewAsync(CancellationToken ct);
}
