using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RustAdminPanel.Application.Assets;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Infrastructure.Assets;

namespace RustAdminPanel.Infrastructure.Services;

public class AssetService(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<AssetService> logger) : IAssetService
{
    public const string HttpClientName = "assets";

    private static readonly (string Extension, string ContentType)[] Formats = [(".jpg", "image/jpeg"), (".png", "image/png")];

    private readonly string root = Path.GetFullPath(config["Assets:StoragePath"] ?? "data/assets");
    private readonly ConcurrentDictionary<string, Lazy<Task>> downloading = new();

    public void Request(AssetKind kind, string key, string sourceUrl)
    {
        if (!AssetKeys.IsValid(key) || !AssetPolicies.For(kind).IsAllowed(sourceUrl))
        {
            logger.LogWarning("Ignored {Kind} asset request: invalid key or URL not allowed ({Key})", kind, key);
            return;
        }
        if (Find(kind, key) is not null) return;
        DownloadOnceAsync(kind, key, sourceUrl);
    }

    public async Task<AssetFileInfo?> GetOrDownloadAsync(AssetKind kind, string sourceUrl)
    {
        if (!AssetPolicies.For(kind).IsAllowed(sourceUrl)) return null;
        string key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sourceUrl)));
        if (Find(kind, key) is null) 
            await DownloadOnceAsync(kind, key, sourceUrl);
        return Find(kind, key);
    }

    private Task DownloadOnceAsync(AssetKind kind, string key, string sourceUrl)
    {
        string id = $"{kind}/{key}";
        return downloading.GetOrAdd(id, _ => new Lazy<Task>(() => Task.Run(async () =>
        {
            try { await DownloadAsync(kind, key, sourceUrl); }
            catch (Exception ex) { logger.LogWarning(ex, "Download of {Kind} asset {Key} failed, it will be tried again on the next request", kind, key); }
            finally { downloading.TryRemove(id, out Lazy<Task>? _); }
        }))).Value;
    }

    public AssetFileInfo? Get(AssetKind kind, string key) => AssetKeys.IsValid(key) ? Find(kind, key) : null;

    private string PathFor(AssetKind kind, string key, string extension) => Path.Combine(root, kind.ToString().ToLowerInvariant(), key + extension);

    private AssetFileInfo? Find(AssetKind kind, string key)
    {
        foreach ((string extension, string contentType) in Formats)
        {
            FileInfo file = new(PathFor(kind, key, extension));
            if (file.Exists)
                return new(file.FullName, contentType, file.Length, file.LastWriteTimeUtc, AssetPolicies.For(kind).CacheSeconds);
        }
        return null;
    }

    private async Task DownloadAsync(AssetKind kind, string key, string sourceUrl)
    {
        AssetPolicy policy = AssetPolicies.For(kind);
        HttpClient client = httpClientFactory.CreateClient(HttpClientName);
        using HttpResponseMessage response = await client.GetAsync(sourceUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        string contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (!policy.ContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Content type '{contentType}' is not allowed");
        if (response.Content.Headers.ContentLength > policy.MaxBytes)
            throw new InvalidOperationException("File is larger than the limit");
        string directory = Path.GetDirectoryName(PathFor(kind, key, ".tmp"))!;
        Directory.CreateDirectory(directory);
        string tempPath = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (FileStream file = File.Create(tempPath))
            await using (Stream body = await response.Content.ReadAsStreamAsync())
                await CopyLimitedAsync(body, file, policy.MaxBytes);
            string extension = DetectExtension(tempPath) ?? throw new InvalidOperationException("File content is not a JPEG or PNG image");
            File.Move(tempPath, PathFor(kind, key, extension), overwrite: true);
            logger.LogInformation("Downloaded {Kind} asset {Key}", kind, key);
        }
        finally
        {
            if (File.Exists(tempPath)) 
                File.Delete(tempPath);
        }
    }

    private static async Task CopyLimitedAsync(Stream source, Stream destination, long maxBytes)
    {
        byte[] buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > maxBytes) throw new InvalidOperationException("File is larger than the limit");
            await destination.WriteAsync(buffer.AsMemory(0, read));
        }
    }

    private static string? DetectExtension(string path)
    {
        Span<byte> head = stackalloc byte[8];
        using FileStream file = File.OpenRead(path);
        if (file.Read(head) < 8) return null;
        if (head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return ".jpg";
        if (head.SequenceEqual<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        return null;
    }
}
