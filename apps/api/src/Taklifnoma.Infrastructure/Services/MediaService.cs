using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Media;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class MediaService : IMediaService
{
    private readonly AppDbContext _dbContext;
    private readonly IAudioIngestService _audioIngestService;
    private readonly IBlobStore _blobStore;
    private readonly IAuditService _auditService;
    private readonly MediaOptions _mediaOptions;

    public MediaService(
        AppDbContext dbContext,
        IAudioIngestService audioIngestService,
        IBlobStore blobStore,
        IAuditService auditService,
        IOptions<MediaOptions> mediaOptions)
    {
        _dbContext = dbContext;
        _audioIngestService = audioIngestService;
        _blobStore = blobStore;
        _auditService = auditService;
        _mediaOptions = mediaOptions.Value;
    }

    public Task<AudioIngestResult> UploadAudioAsync(AudioUploadRequest request, CancellationToken ct = default)
    {
        return _audioIngestService.IngestAsync(request, ct);
    }

    public async Task<IReadOnlyList<MediaAssetDto>> GetCallerAssetsAsync(Guid userId, MediaKind? kind = null, CancellationToken ct = default)
    {
        var query = _dbContext.MediaAssets
            .AsNoTracking()
            .Where(m => m.OwnerId == userId && m.DeletedAt == null);

        if (kind.HasValue)
        {
            query = query.Where(m => m.Kind == kind.Value);
        }

        var assets = await query
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(ct);

        var publicBaseUrl = _mediaOptions.PublicBaseUrl.TrimEnd('/');
        return assets.Select(a => new MediaAssetDto(
            a.Id,
            a.Kind.ToString(),
            a.Mime,
            a.Bytes,
            a.DurationMs,
            $"{publicBaseUrl}/{a.StoragePath}",
            a.OriginalName,
            a.CreatedAt)).ToList();
    }

    public async Task<bool> DeleteAssetAsync(Guid assetId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var asset = await _dbContext.MediaAssets
            .FirstOrDefaultAsync(m => m.Id == assetId && m.DeletedAt == null, ct);

        if (asset == null || (!isAdmin && asset.OwnerId != userId))
        {
            return false;
        }

        asset.DeletedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(ct);

        // Delete from disk only if no other non-deleted asset uses the same key
        var otherUsingKey = await _dbContext.MediaAssets
            .AnyAsync(m => m.Id != asset.Id && m.StoragePath == asset.StoragePath && m.DeletedAt == null, ct);

        if (!otherUsingKey)
        {
            try
            {
                await _blobStore.DeleteAsync(asset.StoragePath, ct);
            }
            catch
            {
                // Best-effort physical file deletion
            }
        }

        await _auditService.RecordAsync(
            action: "media.delete",
            resourceType: "media_asset",
            resourceId: assetId.ToString(),
            outcome: "success",
            actorId: userId,
            cancellationToken: ct);

        return true;
    }
}
