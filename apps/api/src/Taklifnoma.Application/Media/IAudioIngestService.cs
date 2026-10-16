namespace Taklifnoma.Application.Media;

public abstract record AudioIngestResult
{
    public sealed record Success(MediaAssetDto Asset) : AudioIngestResult;
    public sealed record RightsRequired : AudioIngestResult;
    public sealed record UnsupportedMedia : AudioIngestResult;
    public sealed record MediaTooLong : AudioIngestResult;
    public sealed record ProcessingFailed(string Reason) : AudioIngestResult;
    public sealed record QuotaExceeded : AudioIngestResult;
}

public record AudioUploadRequest(
    Stream Content,
    string? OriginalFileName,
    long ContentLength,
    bool RightsConfirmed,
    Guid OwnerId);

public record MediaAssetDto(
    Guid Id,
    string Kind,
    string Mime,
    long Bytes,
    int? DurationMs,
    string Url,
    string? OriginalName,
    DateTimeOffset CreatedAt);

public interface IAudioIngestService
{
    Task<AudioIngestResult> IngestAsync(AudioUploadRequest request, CancellationToken ct = default);
}
