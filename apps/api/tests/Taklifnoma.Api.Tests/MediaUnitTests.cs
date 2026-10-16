#pragma warning disable xUnit1051

using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using Taklifnoma.Application.Media;
using Taklifnoma.Infrastructure.Storage;
using Xunit;

namespace Taklifnoma.Api.Tests;

public class MediaUnitTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly LocalDiskBlobStore _blobStore;

    public MediaUnitTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "taklifnoma_test_media_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);

        var options = Options.Create(new MediaOptions
        {
            Root = _tempRoot,
            Quarantine = Path.Combine(_tempRoot, "quarantine"),
            PublicBaseUrl = "/media"
        });
        _blobStore = new LocalDiskBlobStore(options);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            try
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors in tests
            }
        }
    }

    [Theory]
    // 1. MP3 with ID3 tag
    [InlineData(new byte[] { 0x49, 0x44, 0x33, 0x03, 0x00, 0x00 }, true, "audio/mpeg")]
    // 2. MP3 frame sync (first 11 bits set)
    [InlineData(new byte[] { 0xFF, 0xFB, 0x90, 0x64 }, true, "audio/mpeg")]
    [InlineData(new byte[] { 0xFF, 0xE3, 0x18, 0xC4 }, true, "audio/mpeg")]
    // 3. ADTS AAC (0xFFF1 or 0xFFF9)
    [InlineData(new byte[] { 0xFF, 0xF1, 0x50, 0x80 }, true, "audio/aac")]
    [InlineData(new byte[] { 0xFF, 0xF9, 0x50, 0x80 }, true, "audio/aac")]
    // 4. OGG ("OggS")
    [InlineData(new byte[] { 0x4F, 0x67, 0x67, 0x53, 0x00, 0x02 }, true, "audio/ogg")]
    // 5. M4A / MP4 with 'ftyp' and valid brands
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x4D, 0x34, 0x41, 0x20 }, true, "audio/mp4")] // M4A 
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x6D, 0x70, 0x34, 0x32 }, true, "audio/mp4")] // mp42
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x69, 0x73, 0x6F, 0x6D }, true, "audio/mp4")] // isom
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x64, 0x61, 0x73, 0x68 }, true, "audio/mp4")] // dash
    // 6. Rejected formats
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00 }, false, null)] // WAV
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A }, false, null)] // PNG
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 }, false, null)] // JPEG
    [InlineData(new byte[] { 0x3C, 0x21, 0x44, 0x4F, 0x43, 0x54 }, false, null)] // <!DOCT...
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x6D, 0x70, 0x34, 0x31 }, false, null)] // unsupported brand mp41
    [InlineData(new byte[] { 0x00, 0x01, 0x02 }, false, null)] // short
    [InlineData(new byte[] { }, false, null)] // empty
    public void AudioFormatSniffer_HeaderTable_ClassifiesCorrectly(byte[] header, bool expectedValid, string? expectedMime)
    {
        var isValid = AudioFormatSniffer.IsSupportedAudio(header);
        var mime = AudioFormatSniffer.DetectAudioFormat(header);

        Assert.Equal(expectedValid, isValid);
        Assert.Equal(expectedMime, mime);
    }

    [Fact]
    public void BlobStore_ValidKey_ResolvesInsideRoot()
    {
        var ownerId = Guid.NewGuid();
        var sha = new string('a', 64);
        var key = $"audio/{ownerId}/{sha}.mp3";

        var fullPath = _blobStore.ResolveAndValidatePath(key);

        Assert.StartsWith(_tempRoot, fullPath, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(".mp3", fullPath, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("audio/../secret.txt")]
    [InlineData("audio/../../etc/passwd")]
    [InlineData("/var/lib/media/audio/123.mp3")]
    [InlineData("C:\\Windows\\System32\\cmd.exe")]
    [InlineData("audio/1234/test.mp3")] // invalid guid
    [InlineData("audio/00000000-0000-0000-0000-000000000000/short.mp3")] // not 64 hex
    [InlineData("audio/00000000-0000-0000-0000-000000000000/0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef.wav")] // wrong extension
    [InlineData("images/00000000-0000-0000-0000-000000000000/0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef.mp3")] // wrong folder
    [InlineData("")]
    [InlineData("   ")]
    public void BlobStore_InvalidKeyOrPathTraversal_ThrowsArgumentException(string invalidKey)
    {
        Assert.Throws<ArgumentException>(() => _blobStore.ResolveAndValidatePath(invalidKey));
    }

    [Fact]
    public async Task BlobStore_AtomicWrite_WritesAndCleansUpTempFiles()
    {
        var ownerId = Guid.NewGuid();
        var sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        var key = $"audio/{ownerId}/{sha}.mp3";

        var testBytes = Encoding.UTF8.GetBytes("Test audio content for atomic write");
        using var stream = new MemoryStream(testBytes);

        // PutAsync writes atomically
        await _blobStore.PutAsync(key, stream);

        // File must exist
        Assert.True(_blobStore.Exists(key));

        // Content must match
        await using (var readStream = await _blobStore.OpenReadAsync(key))
        {
            Assert.NotNull(readStream);
            using var ms = new MemoryStream();
            await readStream.CopyToAsync(ms);
            Assert.Equal(testBytes, ms.ToArray());
        }

        // Check that no temporary files (*.tmp) remain in the directory
        var targetDir = Path.GetDirectoryName(_blobStore.ResolveAndValidatePath(key))!;
        var tempFiles = Directory.GetFiles(targetDir, "*.tmp");
        Assert.Empty(tempFiles);

        // DeleteAsync removes the file
        await _blobStore.DeleteAsync(key);
        Assert.False(_blobStore.Exists(key));
    }

    [Fact]
    public void MediaOptions_CustomFfmpegAndFfprobePaths_ArePreserved()
    {
        var options = new MediaOptions
        {
            FfmpegPath = "/custom/bin/ffmpeg",
            FfprobePath = "/custom/bin/ffprobe"
        };

        Assert.Equal("/custom/bin/ffmpeg", options.FfmpegPath);
        Assert.Equal("/custom/bin/ffprobe", options.FfprobePath);
    }

    [Fact]
    public async Task ProcessPipe_ConcurrentRead_LargeStderr_DoesNotDeadlock()
    {
        var isWindows = OperatingSystem.IsWindows();
        var fileName = isWindows ? "cmd.exe" : "/bin/sh";
        var args = isWindows
            ? "/c for /L %i in (1,1,2000) do @echo LargeStderrBlockNumber_%i_TestingProcessBufferDeadlockPrevention 1>&2"
            : "-c 'for i in $(seq 1 2000); do echo \"LargeStderrBlockNumber_$i_TestingProcessBufferDeadlockPrevention\" >&2; done'";

        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };
        process.Start();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

        await process.WaitForExitAsync(cts.Token);
        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        Assert.True(stderr.Length > 10000, $"Expected >10KB stderr, got {stderr.Length} chars");
    }

    [Fact]
    public async Task ProcessPipe_Timeout_KillsProcessTree()
    {
        var isWindows = OperatingSystem.IsWindows();
        var fileName = isWindows ? "cmd.exe" : "/bin/sh";
        var args = isWindows
            ? "/c ping -n 30 127.0.0.1 > nul"
            : "-c 'sleep 30'";

        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };
        process.Start();

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));

        var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

        var wasKilled = false;
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
                wasKilled = true;
            }
            catch { }
        }

        Assert.True(wasKilled);
        Assert.True(process.HasExited);
    }
}
