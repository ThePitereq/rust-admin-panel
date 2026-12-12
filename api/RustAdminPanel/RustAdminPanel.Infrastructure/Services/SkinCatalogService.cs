using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class SkinCatalogService(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopes,
    IAssetService assets,
    IConfiguration config,
    ILogger<SkinCatalogService> logger) : ISkinCatalogService
{
    private const string KeyedDetailsUrl = "https://api.steampowered.com/IPublishedFileService/GetDetails/v1/";
    private const string DetailsUrl = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
    private const int MaxIdsPerRequest = 100;
    private static readonly TimeSpan RecheckUnknownAfter = TimeSpan.FromDays(1);
    private static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<long, DateTime> nextAttempt = new();

    private record DetailsResponse(DetailsBody? Response);
    private record DetailsBody([property: JsonPropertyName("publishedfiledetails")] List<FileDetails>? Files);
    private record FileDetails(
        [property: JsonPropertyName("publishedfileid")] string PublishedFileId,
        int Result,
        string? Title,
        [property: JsonPropertyName("preview_url")] string? PreviewUrl);

    public void Refresh(IReadOnlyCollection<long> skinIds)
    {
        DateTime now = DateTime.UtcNow;
        long[] due = skinIds.Where(id => id > 0).Distinct().Where(id => !nextAttempt.TryGetValue(id, out DateTime next) || next <= now).ToArray();
        if (due.Length == 0) return;
        foreach (long id in due) nextAttempt[id] = now + RetryAfter;
        Task.Run(async () => {
            try { await RefreshAsync(due); }
            catch (Exception ex) { logger.LogWarning("Skin lookup failed: {Error} {Message}", ex.GetType().Name, ex.Message); }
        });
    }

    private async Task RefreshAsync(long[] skinIds)
    {
        using IServiceScope scope = scopes.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Dictionary<long, SkinInfo> known = await db.SkinInfos.Where(s => skinIds.Contains(s.SkinId)).ToDictionaryAsync(s => s.SkinId);
        DateTime staleBefore = DateTime.UtcNow - RecheckUnknownAfter;
        List<long> toAsk = [];
        foreach (long id in skinIds)
        {
            if (!known.TryGetValue(id, out SkinInfo? info)) toAsk.Add(id);
            else if (info.Title.Length == 0 && info.CheckedAt < staleBefore) toAsk.Add(id);
            else if (info.PreviewUrl.Length > 0) assets.Request(AssetKind.ItemSkin, Key(id), info.PreviewUrl);
        }
        HttpClient client = httpClientFactory.CreateClient(SteamAvatarService.HttpClientName);
        foreach (long[] batch in toAsk.Chunk(MaxIdsPerRequest))
        {
            List<KeyValuePair<string, string>> form = [new("itemcount", batch.Length.ToString(CultureInfo.InvariantCulture))];
            for (int i = 0; i < batch.Length; i++)
                form.Add(new($"publishedfileids[{i}]", batch[i].ToString(CultureInfo.InvariantCulture)));
            string? apiKey = config["Steam:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey)) form.Add(new("key", apiKey));
            using FormUrlEncodedContent content = new(form);
            using HttpResponseMessage response = string.IsNullOrWhiteSpace(apiKey) ? await client.PostAsync(DetailsUrl, content) : await client.GetAsync($"{KeyedDetailsUrl}?{await content.ReadAsStringAsync()}");
            response.EnsureSuccessStatusCode();
            DetailsResponse? details = await response.Content.ReadFromJsonAsync<DetailsResponse>();
            Dictionary<string, FileDetails> found = details?.Response?.Files?.ToDictionary(f => f.PublishedFileId, f => f) ?? [];
            foreach (long id in batch)
            {
                found.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out FileDetails? file);
                bool ok = file is { Result: 1 };
                if (!known.TryGetValue(id, out SkinInfo? info))
                {
                    info = new() { SkinId = id };
                    db.SkinInfos.Add(info);
                    known[id] = info;
                }
                info.Title = ok ? file!.Title ?? string.Empty : string.Empty;
                info.PreviewUrl = ok ? file!.PreviewUrl ?? string.Empty : string.Empty;
                info.CheckedAt = DateTime.UtcNow;
                if (info.PreviewUrl.Length > 0) 
                    assets.Request(AssetKind.ItemSkin, Key(id), info.PreviewUrl);
            }
            await db.SaveChangesAsync();
        }
    }

    public static string Key(long skinId) => skinId.ToString(CultureInfo.InvariantCulture);
}
