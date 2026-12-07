using RustAdminPanel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Infrastructure.Services;

namespace RustAdminPanel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(config.GetConnectionString("Default")));
        services.AddScoped<IIngestService, IngestService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IStatsService, StatsService>();
        services.AddScoped<IAccountService, AccountService>();
        return services;
    }
}