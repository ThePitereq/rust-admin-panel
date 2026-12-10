using System.Text.RegularExpressions;

namespace RustAdminPanel.Application.Assets;

public static partial class AssetKeys
{
    public static bool IsValid(string? key) => key is not null && KeyPattern().IsMatch(key);

    [GeneratedRegex(@"^[A-Za-z0-9_-][A-Za-z0-9._-]{0,127}$")]
    private static partial Regex KeyPattern();
}
