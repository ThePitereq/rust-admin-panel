using RustAdminPanel.Domain.Entities;

namespace RustAdminPanel.Application.Interfaces;

public record AssetFileInfo(string Path, string ContentType, long Size, DateTime LastModified, int CacheSeconds);

public interface IAssetService
{
    void Request(AssetKind kind, string key, string sourceUrl);

    Task<AssetFileInfo?> GetOrDownloadAsync(AssetKind kind, string sourceUrl);

    AssetFileInfo? Get(AssetKind kind, string key);
}
