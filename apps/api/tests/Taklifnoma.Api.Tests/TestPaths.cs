namespace Taklifnoma.Api.Tests;

internal static class TestPaths
{
    private static readonly Lazy<string> KitRootLazy = new(FindKitRoot);

    public static string KitRoot => KitRootLazy.Value;

    private static string FindKitRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "packages", "kit");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Could not find 'packages/kit' directory from base directory '{AppContext.BaseDirectory}'.");
    }
}
