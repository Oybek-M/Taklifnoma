using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Taklifnoma.Application.Media;

namespace Taklifnoma.Infrastructure.Storage;

public partial class LocalDiskBlobStore : IBlobStore
{
    private static readonly Regex KeyRegex = CreateKeyRegex();

    private readonly string _rootPath;

    public LocalDiskBlobStore(IOptions<MediaOptions> options)
    {
        var configuredRoot = options.Value.Root;
        _rootPath = Path.GetFullPath(configuredRoot);
    }

    public async Task PutAsync(string key, Stream content, CancellationToken ct = default)
    {
        var targetPath = ResolveAndValidatePath(key);
        var dir = Path.GetDirectoryName(targetPath)!;
        Directory.CreateDirectory(dir);

        var tempPath = Path.Combine(dir, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var fileStream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await content.CopyToAsync(fileStream, ct);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Ignore cleanup errors on temp file
                }
            }
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default)
    {
        var targetPath = ResolveAndValidatePath(key);
        if (!File.Exists(targetPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(targetPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var targetPath = ResolveAndValidatePath(key);
        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        return Task.CompletedTask;
    }

    public bool Exists(string key)
    {
        var targetPath = ResolveAndValidatePath(key);
        return File.Exists(targetPath);
    }

    public string ResolveAndValidatePath(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !KeyRegex.IsMatch(key))
        {
            throw new ArgumentException("Invalid media key format. Keys must match audio/{ownerId}/{sha256}.mp3 pattern.", nameof(key));
        }

        var fullRoot = Path.GetFullPath(_rootPath);
        var rootWithSeparator = fullRoot.EndsWith(Path.DirectorySeparatorChar)
            ? fullRoot
            : fullRoot + Path.DirectorySeparatorChar;

        var normalizedKey = key.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(fullRoot, normalizedKey));

        if (!combined.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Path traversal attempt detected", nameof(key));
        }

        return combined;
    }

    [GeneratedRegex(@"^audio/[0-9a-fA-F\-]{36}/[0-9a-fA-F]{64}\.mp3$")]
    private static partial Regex CreateKeyRegex();
}
