namespace Taklifnoma.Infrastructure.Services;

public static class FfmpegLocator
{
    public static string FfmpegPath { get; } = ResolveBinary("ffmpeg");
    public static string FfprobePath { get; } = ResolveBinary("ffprobe");

    public static bool IsAvailable =>
        !string.IsNullOrWhiteSpace(FfmpegPath) &&
        !string.IsNullOrWhiteSpace(FfprobePath) &&
        (File.Exists(FfmpegPath) || !OperatingSystem.IsWindows());

    public static string ResolveBinary(string binaryName)
    {
        var exeName = OperatingSystem.IsWindows() && !binaryName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? binaryName + ".exe"
            : binaryName;

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        var userPath = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? "";
        var machinePath = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine) ?? "";

        var allPaths = $"{pathEnv};{userPath};{machinePath}".Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        foreach (var dir in allPaths)
        {
            try
            {
                var candidate = Path.Combine(dir.Trim('\"', ' '), exeName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch
            {
                // Ignore invalid path format entries
            }
        }

        return binaryName;
    }
}
