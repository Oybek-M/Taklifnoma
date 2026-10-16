using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Media;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Persistence;

namespace Taklifnoma.Infrastructure.Services;

public class AudioIngestService : IAudioIngestService
{
    private const long MaxAudioQuotaBytes = 50 * 1024 * 1024; // 50 MiB
    private const double MaxDurationSeconds = 360.0; // 6 minutes
    private const int TranscodeTimeoutSeconds = 60;

    private static readonly SemaphoreSlim TranscodeSemaphore = new(2, 2);

    private readonly AppDbContext _dbContext;
    private readonly IBlobStore _blobStore;
    private readonly IAuditService _auditService;
    private readonly MediaOptions _mediaOptions;
    private readonly ILogger<AudioIngestService> _logger;

    public AudioIngestService(
        AppDbContext dbContext,
        IBlobStore blobStore,
        IAuditService auditService,
        IOptions<MediaOptions> mediaOptions,
        ILogger<AudioIngestService> logger)
    {
        _dbContext = dbContext;
        _blobStore = blobStore;
        _auditService = auditService;
        _mediaOptions = mediaOptions.Value;
        _logger = logger;
    }

    public async Task<AudioIngestResult> IngestAsync(AudioUploadRequest request, CancellationToken ct = default)
    {
        if (!request.RightsConfirmed)
        {
            return new AudioIngestResult.RightsRequired();
        }

        var quarantineDir = Path.GetFullPath(_mediaOptions.Quarantine);
        Directory.CreateDirectory(quarantineDir);

        var quarantineFile = Path.Combine(quarantineDir, $"{Guid.NewGuid():N}.raw");
        var transcodedFile = Path.Combine(quarantineDir, $"{Guid.NewGuid():N}.mp3");

        try
        {
            // 1. Copy upload to quarantine file
            await using (var rawFs = new FileStream(quarantineFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await request.Content.CopyToAsync(rawFs, ct);
            }

            // 2. Magic bytes check
            var header = new byte[64];
            int readBytes;
            await using (var rawReadFs = new FileStream(quarantineFile, FileMode.Open, FileAccess.Read, FileShare.Read, 64, useAsync: true))
            {
                readBytes = await rawReadFs.ReadAsync(header.AsMemory(0, 64), ct);
            }

            if (!AudioFormatSniffer.IsSupportedAudio(header.AsSpan(0, readBytes)))
            {
                return new AudioIngestResult.UnsupportedMedia();
            }

            // 3. Probe with ffprobe
            var probeResult = await ProbeAudioAsync(quarantineFile, ct);
            if (probeResult == null)
            {
                return new AudioIngestResult.ProcessingFailed("Failed to probe audio file.");
            }

            if (!probeResult.Value.IsValidAudio)
            {
                return new AudioIngestResult.UnsupportedMedia();
            }

            if (probeResult.Value.DurationSeconds > MaxDurationSeconds)
            {
                return new AudioIngestResult.MediaTooLong();
            }

            // 4. Transcode with ffmpeg (at most 2 concurrent jobs)
            var transcodeSuccess = await TranscodeAsync(quarantineFile, transcodedFile, ct);
            if (!transcodeSuccess)
            {
                return new AudioIngestResult.ProcessingFailed("Audio transcoding failed or timed out.");
            }

            // 5. Compute SHA-256 of the output MP3
            string sha256Hex;
            long outputBytes;
            await using (var outStream = new FileStream(transcodedFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            {
                var hashBytes = await SHA256.HashDataAsync(outStream, ct);
                sha256Hex = Convert.ToHexStringLower(hashBytes);
                outputBytes = outStream.Length;
            }

            var storageKey = $"audio/{request.OwnerId}/{sha256Hex}.mp3";

            // 6. Deduplication check: existing asset with same owner and sha256
            var existingAsset = await _dbContext.MediaAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.OwnerId == request.OwnerId &&
                                          m.Kind == MediaKind.Audio &&
                                          m.Sha256 == sha256Hex &&
                                          m.DeletedAt == null, ct);

            if (existingAsset != null)
            {
                return new AudioIngestResult.Success(MapToDto(existingAsset));
            }

            // 7. Check 50 MiB owner quota
            var currentBytes = await _dbContext.MediaAssets
                .Where(m => m.OwnerId == request.OwnerId && m.Kind == MediaKind.Audio && m.DeletedAt == null)
                .SumAsync(m => m.Bytes, ct);

            if (currentBytes + outputBytes > MaxAudioQuotaBytes)
            {
                return new AudioIngestResult.QuotaExceeded();
            }

            // 8. Store in BlobStore
            await using (var storeStream = new FileStream(transcodedFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            {
                await _blobStore.PutAsync(storageKey, storeStream, ct);
            }

            // 9. Save MediaAsset entity
            var trimmedName = request.OriginalFileName?.Trim();
            if (trimmedName != null && trimmedName.Length > 200)
            {
                trimmedName = trimmedName[..200];
            }

            var durationMs = (int)Math.Round(probeResult.Value.DurationSeconds * 1000.0);

            var asset = new MediaAsset
            {
                Id = Guid.CreateVersion7(),
                OwnerId = request.OwnerId,
                Kind = MediaKind.Audio,
                Mime = "audio/mpeg",
                Bytes = outputBytes,
                Sha256 = sha256Hex,
                DurationMs = durationMs,
                StoragePath = storageKey,
                OriginalName = string.IsNullOrWhiteSpace(trimmedName) ? null : trimmedName,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.MediaAssets.Add(asset);
            await _dbContext.SaveChangesAsync(ct);

            await _auditService.RecordAsync(
                action: "media.upload",
                resourceType: "media_asset",
                resourceId: asset.Id.ToString(),
                outcome: "success",
                actorId: request.OwnerId,
                cancellationToken: ct);

            return new AudioIngestResult.Success(MapToDto(asset));
        }
        finally
        {
            if (File.Exists(quarantineFile))
            {
                try { File.Delete(quarantineFile); } catch { }
            }

            if (File.Exists(transcodedFile))
            {
                try { File.Delete(transcodedFile); } catch { }
            }
        }
    }

    private string GetFfmpegPath() =>
        !string.IsNullOrWhiteSpace(_mediaOptions.FfmpegPath)
            ? _mediaOptions.FfmpegPath
            : FfmpegLocator.FfmpegPath;

    private string GetFfprobePath() =>
        !string.IsNullOrWhiteSpace(_mediaOptions.FfprobePath)
            ? _mediaOptions.FfprobePath
            : FfmpegLocator.FfprobePath;

    private async Task<(bool IsValidAudio, double DurationSeconds)?> ProbeAudioAsync(string filePath, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = GetFfprobePath(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("error");
            psi.ArgumentList.Add("-show_entries");
            psi.ArgumentList.Add("format=duration:stream=codec_type");
            psi.ArgumentList.Add("-of");
            psi.ArgumentList.Add("json");
            psi.ArgumentList.Add(filePath);

            using var process = new Process { StartInfo = psi };
            process.Start();

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(15));

            var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch { }

                _logger.LogWarning("ffprobe process killed due to timeout or cancellation");
                return null;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("ffprobe exited with code {ExitCode}: {Stderr}", process.ExitCode, stderr);
                return null;
            }

            var doc = JsonNode.Parse(stdout);
            if (doc == null)
            {
                return null;
            }

            // Streams check: exactly one audio stream
            var streams = doc["streams"]?.AsArray();
            var audioStreamCount = 0;
            if (streams != null)
            {
                foreach (var stream in streams)
                {
                    var codecType = stream?["codec_type"]?.ToString();
                    if (codecType == "audio")
                    {
                        audioStreamCount++;
                    }
                }
            }

            if (audioStreamCount != 1)
            {
                _logger.LogWarning("Expected exactly 1 audio stream, found {Count}", audioStreamCount);
                return (false, 0);
            }

            // Duration check
            var durationStr = doc["format"]?["duration"]?.ToString();
            if (string.IsNullOrWhiteSpace(durationStr) && streams != null)
            {
                // Fallback to stream duration
                foreach (var stream in streams)
                {
                    if (stream?["codec_type"]?.ToString() == "audio")
                    {
                        durationStr = stream["duration"]?.ToString();
                        break;
                    }
                }
            }

            if (!double.TryParse(durationStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var durationSec))
            {
                _logger.LogWarning("Could not parse audio duration: {DurationStr}", durationStr);
                return null;
            }

            return (true, durationSec);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ffprobe execution failed");
            return null;
        }
    }

    private async Task<bool> TranscodeAsync(string inputFile, string outputFile, CancellationToken ct)
    {
        await TranscodeSemaphore.WaitAsync(ct);
        try
        {
            // In production the container has no outbound network.
            var psi = new ProcessStartInfo
            {
                FileName = GetFfmpegPath(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            psi.ArgumentList.Add("-nostdin");
            psi.ArgumentList.Add("-hide_banner");
            psi.ArgumentList.Add("-y");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(inputFile);
            psi.ArgumentList.Add("-vn");
            psi.ArgumentList.Add("-map_metadata");
            psi.ArgumentList.Add("-1");
            psi.ArgumentList.Add("-ac");
            psi.ArgumentList.Add("2");
            psi.ArgumentList.Add("-ar");
            psi.ArgumentList.Add("44100");
            psi.ArgumentList.Add("-af");
            psi.ArgumentList.Add("loudnorm=I=-16:TP=-1.5:LRA=11");
            psi.ArgumentList.Add("-c:a");
            psi.ArgumentList.Add("libmp3lame");
            psi.ArgumentList.Add("-b:a");
            psi.ArgumentList.Add("128k");
            psi.ArgumentList.Add(outputFile);

            using var process = new Process { StartInfo = psi };
            process.Start();

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(TranscodeTimeoutSeconds));

            var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch { }

                _logger.LogWarning("ffmpeg transcoding process killed due to timeout or cancellation");
                return false;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("ffmpeg exited with code {ExitCode}: {Stderr}", process.ExitCode, stderr);
                return false;
            }

            return File.Exists(outputFile) && new FileInfo(outputFile).Length > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during ffmpeg transcoding");
            return false;
        }
        finally
        {
            TranscodeSemaphore.Release();
        }
    }

    private MediaAssetDto MapToDto(MediaAsset asset)
    {
        var publicBaseUrl = _mediaOptions.PublicBaseUrl.TrimEnd('/');
        var url = $"{publicBaseUrl}/{asset.StoragePath}";

        return new MediaAssetDto(
            asset.Id,
            asset.Kind.ToString(),
            asset.Mime,
            asset.Bytes,
            asset.DurationMs,
            url,
            asset.OriginalName,
            asset.CreatedAt);
    }
}
