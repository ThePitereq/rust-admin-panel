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
        services.AddScoped<IMapService, MapService>();
        services.AddScoped<IMarkerService, MarkerService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddSingleton<IAssetService, AssetService>();
        services.AddSingleton<ISteamAvatarService, SteamAvatarService>();
        services.AddSingleton<ISkinCatalogService, SkinCatalogService>();
        services.AddHttpClient(SteamAvatarService.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(15));
        services 
            .AddHttpClient(AssetService.HttpClientName, client => {
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("RustAdminPanel/1.0");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectTimeout = TimeSpan.FromSeconds(10),
            });
        return services;
    }
}