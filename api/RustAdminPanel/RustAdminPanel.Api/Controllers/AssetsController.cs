using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using RustAdminPanel.Application.Assets;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;

namespace RustAdminPanel.Api.Controllers;

[ApiController]
[Route("api/assets")]
[AllowAnonymous]
public class AssetsController(IAssetService assets) : ControllerBase
{
    private const int ImmutableAfterSeconds = 365 * 24 * 3600;

    [HttpGet("{kind}/{key}")]
    public IActionResult Get(string kind, string key)
    {
        if (!Enum.TryParse(kind, ignoreCase: true, out AssetKind assetKind) || !Enum.IsDefined(assetKind) || !AssetKeys.IsValid(key))
            return NotFound();
        return Serve(assets.Get(assetKind, key));
    }

    [HttpGet("icon")]
    public async Task<IActionResult> Icon([FromQuery] string url) => Serve(await assets.GetOrDownloadAsync(AssetKind.Item, url));

    private IActionResult Serve(AssetFileInfo? file)
    {
        if (file is null)
            return NotFound();
        Response.Headers.CacheControl = $"public, max-age={file.CacheSeconds}" + (file.CacheSeconds >= ImmutableAfterSeconds ? ", immutable" : "");
        EntityTagHeaderValue etag = new($"\"{file.Size:x}-{file.LastModified.Ticks:x}\"");
        return PhysicalFile(file.Path, file.ContentType, file.LastModified, etag);
    }
}
