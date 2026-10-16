using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taklifnoma.Application.Media;
using Taklifnoma.Domain;

namespace Taklifnoma.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/media")]
public class MediaController : ControllerBase
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MiB
    private const long MaxRequestBodyLimit = 10 * 1024 * 1024 + 512 * 1024; // 10.5 MiB

    private readonly IMediaService _mediaService;

    public MediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpPost("audio")]
    [RequestSizeLimit(MaxRequestBodyLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBodyLimit)]
    public async Task<IActionResult> UploadAudio(
        [FromForm] IFormFile? file,
        [FromForm] bool rightsConfirmed = false,
        CancellationToken ct = default)
    {
        var (userId, _) = GetCallerInfo();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "An audio file is required in the 'file' field."
            });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new ProblemDetails
            {
                Status = StatusCodes.Status413PayloadTooLarge,
                Title = "Payload Too Large",
                Detail = "Audio file must not exceed 10 MiB."
            });
        }

        if (!rightsConfirmed)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Unprocessable Entity",
                Detail = "Rights confirmation is required to upload audio.",
                Extensions = { ["code"] = "MEDIA_RIGHTS_REQUIRED" }
            });
        }

        await using var stream = file.OpenReadStream();
        var uploadRequest = new AudioUploadRequest(
            Content: stream,
            OriginalFileName: file.FileName,
            ContentLength: file.Length,
            RightsConfirmed: rightsConfirmed,
            OwnerId: userId);

        var result = await _mediaService.UploadAudioAsync(uploadRequest, ct);

        return result switch
        {
            AudioIngestResult.Success s =>
                StatusCode(StatusCodes.Status201Created, new
                {
                    id = s.Asset.Id,
                    durationMs = s.Asset.DurationMs,
                    bytes = s.Asset.Bytes,
                    url = s.Asset.Url
                }),

            AudioIngestResult.RightsRequired =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = "Rights confirmation is required to upload audio.",
                    Extensions = { ["code"] = "MEDIA_RIGHTS_REQUIRED" }
                }),

            AudioIngestResult.UnsupportedMedia =>
                StatusCode(StatusCodes.Status415UnsupportedMediaType, new ProblemDetails
                {
                    Status = StatusCodes.Status415UnsupportedMediaType,
                    Title = "Unsupported Media Type",
                    Detail = "Unsupported audio format. Supported formats: MP3, M4A/AAC, OGG.",
                    Extensions = { ["code"] = "MEDIA_UNSUPPORTED" }
                }),

            AudioIngestResult.MediaTooLong =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = "Audio duration exceeds maximum allowed length of 6 minutes.",
                    Extensions = { ["code"] = "MEDIA_TOO_LONG" }
                }),

            AudioIngestResult.QuotaExceeded =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = "Media quota exceeded. Total audio storage limit is 50 MiB.",
                    Extensions = { ["code"] = "MEDIA_QUOTA" }
                }),

            AudioIngestResult.ProcessingFailed f =>
                UnprocessableEntity(new ProblemDetails
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Unprocessable Entity",
                    Detail = f.Reason,
                    Extensions = { ["code"] = "MEDIA_PROCESSING_FAILED" }
                }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetCallerMedia([FromQuery] string? kind, CancellationToken ct)
    {
        var (userId, _) = GetCallerInfo();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        MediaKind? mediaKind = null;
        if (!string.IsNullOrWhiteSpace(kind) && Enum.TryParse<MediaKind>(kind, true, out var parsed))
        {
            mediaKind = parsed;
        }

        var assets = await _mediaService.GetCallerAssetsAsync(userId, mediaKind, ct);
        return Ok(assets);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteMedia(Guid id, CancellationToken ct)
    {
        var (userId, isAdmin) = GetCallerInfo();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var deleted = await _mediaService.DeleteAssetAsync(id, userId, isAdmin, ct);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private (Guid UserId, bool IsAdmin) GetCallerInfo()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub")?.Value;
        _ = Guid.TryParse(idStr, out var userId);
        var isAdmin = User.IsInRole(AppRoles.Admin) ||
                      User.IsInRole(AppRoles.SuperAdmin) ||
                      User.HasClaim(ClaimTypes.Role, AppRoles.Admin) ||
                      User.HasClaim(ClaimTypes.Role, AppRoles.SuperAdmin) ||
                      User.HasClaim("role", AppRoles.Admin) ||
                      User.HasClaim("role", AppRoles.SuperAdmin);
        return (userId, isAdmin);
    }
}
