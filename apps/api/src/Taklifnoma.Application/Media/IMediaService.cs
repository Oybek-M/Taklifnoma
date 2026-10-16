using Taklifnoma.Domain;

namespace Taklifnoma.Application.Media;

public interface IMediaService
{
    Task<AudioIngestResult> UploadAudioAsync(AudioUploadRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<MediaAssetDto>> GetCallerAssetsAsync(Guid userId, MediaKind? kind = null, CancellationToken ct = default);
    Task<bool> DeleteAssetAsync(Guid assetId, Guid userId, bool isAdmin, CancellationToken ct = default);
}
