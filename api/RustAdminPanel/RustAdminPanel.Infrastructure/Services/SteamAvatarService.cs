using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class SteamAvatarService(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopes,
    IAssetService assets,
    IConfiguration config,
    ILogger<SteamAvatarService> logger) : ISteamAvatarService
{
    public const string HttpClientName = "steam";

    private const string SummariesUrl = "https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/";
    private const int MaxIdsPerRequest = 100; // limit of the Steam API
    private static readonly TimeSpan RefreshAfter = TimeSpan.FromDays(1);
    private static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<long, DateTime> nextAttempt = new();

    private record SummariesResponse(SummariesBody? Response);
    private record SummariesBody(List<Summary>? Players);
    private record Summary(string SteamId, string? AvatarHash, string? AvatarMedium);

    public void Refresh(IReadOnlyCollection<long> steamIds)
    {
        string? apiKey = config["Steam:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey)) return;
        DateTime now = DateTime.UtcNow;
        long[] due = steamIds.Distinct().Where(id => !nextAttempt.TryGetValue(id, out DateTime next) || next <= now).ToArray();
        if (due.Length == 0) return;
        foreach (long id in due) nextAttempt[id] = now + RetryAfter;
        Task.Run(async () => {
            try { await RefreshAsync(apiKey, due); }
            catch (Exception ex) { logger.LogWarning("Steam avatar lookup failed: {Error} {Message}", ex.GetType().Name, ex.Message); }
        });
    }

    private async Task RefreshAsync(string apiKey, long[] steamIds)
    {
        using IServiceScope scope = scopes.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        DateTime staleBefore = DateTime.UtcNow - RefreshAfter;
        List<Player> players = await db.Players.Where(p => steamIds.Contains(p.SteamId) && (p.AvatarCheckedAt == null || p.AvatarCheckedAt < staleBefore)).ToListAsync();
        HttpClient client = httpClientFactory.CreateClient(HttpClientName);
        foreach (Player[] batch in players.Chunk(MaxIdsPerRequest))
        {
            string ids = string.Join(',', batch.Select(p => p.SteamId.ToString(CultureInfo.InvariantCulture)));
            SummariesResponse? summaries = await client.GetFromJsonAsync<SummariesResponse>($"{SummariesUrl}?key={Uri.EscapeDataString(apiKey)}&steamids={ids}");
            Dictionary<string, Summary> found = summaries?.Response?.Players?.ToDictionary(s => s.SteamId) ?? [];
            foreach (Player player in batch)
            {
                player.AvatarCheckedAt = DateTime.UtcNow;
                if (!found.TryGetValue(player.SteamId.ToString(CultureInfo.InvariantCulture), out Summary? summary)) continue;
                if (string.IsNullOrEmpty(summary.AvatarHash) || string.IsNullOrEmpty(summary.AvatarMedium)) continue;
                player.AvatarHash = summary.AvatarHash;
                assets.Request(AssetKind.Avatar, summary.AvatarHash, summary.AvatarMedium);
            }
            await db.SaveChangesAsync();
        }
    }
}
