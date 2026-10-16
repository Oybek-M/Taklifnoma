using System.Diagnostics;
using System.Runtime.CompilerServices;
using Taklifnoma.Infrastructure.Services;
using Xunit;

namespace Taklifnoma.Api.Tests;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class FfmpegFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> HasFfmpeg = new(CheckFfmpegAvailability);

    public FfmpegFactAttribute([CallerFilePath] string? sourceFile = null, [CallerLineNumber] int sourceLineNumber = 0)
        : base(sourceFile, sourceLineNumber)
    {
        if (!HasFfmpeg.Value)
        {
            Skip = "ffmpeg or ffprobe is not installed on PATH";
        }
    }

    public static bool IsAvailable => HasFfmpeg.Value;

    private static bool CheckFfmpegAvailability()
    {
        try
        {
            var psiFfmpeg = new ProcessStartInfo
            {
                FileName = FfmpegLocator.FfmpegPath,
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var procFfmpeg = Process.Start(psiFfmpeg);
            if (procFfmpeg == null)
            {
                return false;
            }

            if (!procFfmpeg.WaitForExit(3000) || procFfmpeg.ExitCode != 0)
            {
                return false;
            }

            var psiFfprobe = new ProcessStartInfo
            {
                FileName = FfmpegLocator.FfprobePath,
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var procFfprobe = Process.Start(psiFfprobe);
            if (procFfprobe == null)
            {
                return false;
            }

            return procFfprobe.WaitForExit(3000) && procFfprobe.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
