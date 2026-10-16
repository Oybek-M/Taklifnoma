using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taklifnoma.Application.Media;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[AllowAnonymous]
public partial class MediaServingController : ControllerBase
{
    private static readonly Regex KeyRegex = CreateKeyRegex();

    private readonly IBlobStore _blobStore;

    public MediaServingController(IBlobStore blobStore)
    {
        _blobStore = blobStore;
    }

    [HttpGet("media/{**key}")]
    public async Task<IActionResult> ServeMedia(string? key, CancellationToken ct)
    {
        var cleanKey = key?.TrimStart('/');
        if (string.IsNullOrWhiteSpace(cleanKey) || !KeyRegex.IsMatch(cleanKey))
        {
            return NotFound();
        }

        var stream = await _blobStore.OpenReadAsync(cleanKey, ct);
        if (stream == null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(stream, "audio/mpeg", enableRangeProcessing: true);
    }

    [GeneratedRegex(@"^audio/[0-9a-fA-F\-]{36}/[0-9a-fA-F]{64}\.mp3$")]
    private static partial Regex CreateKeyRegex();
}
