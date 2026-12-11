using RustAdminPanel.Domain.Entities;

namespace RustAdminPanel.Infrastructure.Assets;

public record AssetPolicy(string[] AllowedHosts, long MaxBytes, string[] ContentTypes, int CacheSeconds)
{
    public bool IsAllowed(string url) => Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps && IsAllowedHost(uri.IdnHost);

    private bool IsAllowedHost(string host) => AllowedHosts.Any(allowed => allowed.StartsWith('.') ? host.EndsWith(allowed, StringComparison.OrdinalIgnoreCase) : host.Equals(allowed, StringComparison.OrdinalIgnoreCase));
}

public static class AssetPolicies
{
    private const int Year = 365 * 24 * 3600;
    private const int Month = 30 * 24 * 3600;
    private const int Day = 24 * 3600;

    private static readonly string[] Images = ["image/jpeg", "image/png"];

    private static readonly Dictionary<AssetKind, AssetPolicy> Policies = new()
    {
        [AssetKind.Map] = new(["files.facepunch.com"], 40 * 1024 * 1024, Images, Year), //Map preview
        [AssetKind.Avatar] = new([".steamstatic.com"], 2 * 1024 * 1024, Images, Day), //User avatars
        [AssetKind.Item] = new(["cdn.carbonmod.gg"], 40 * 1024 * 1024, Images, Month), //Vanilla item icons
        [AssetKind.ItemSkin] = new([".steamusercontent.com", ".akamaihd.net"], 10 * 1024 * 1024, Images, Month), //Skinned item icons
    };

    public static AssetPolicy For(AssetKind kind) => Policies[kind];
}
