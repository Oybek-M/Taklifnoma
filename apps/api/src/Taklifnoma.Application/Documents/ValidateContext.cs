using System.Text.Json;

namespace Taklifnoma.Application.Documents;

/// <summary>
/// The ids a document may refer to. A null set switches the matching check off, exactly like the
/// kit's validator does when it is given no set.
/// </summary>
public sealed record ValidateContext(
    IReadOnlySet<string>? KnownFonts = null,
    IReadOnlySet<string>? KnownPresets = null,
    IReadOnlySet<string>? KnownOrnaments = null)
{
    /// <summary>
    /// Reads <c>registry.v1.json</c>, which the kit exports, from the embedded resources.
    /// Returns null when the kit has not published a registry yet, so the id checks stay off.
    /// </summary>
    public static ValidateContext? FromEmbeddedRegistry()
    {
        var assembly = typeof(ValidateContext).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("registry.v1.json", StringComparison.Ordinal));
        if (name is null)
        {
            return null;
        }

        using var stream = assembly.GetManifestResourceStream(name)!;
        using var json = JsonDocument.Parse(stream);
        return new ValidateContext(
            ReadIds(json.RootElement, "fonts"),
            ReadIds(json.RootElement, "presets"),
            ReadIds(json.RootElement, "ornaments"));
    }

    /// <summary>
    /// Reads <c>registry.v1.json</c> from embedded resources. Throws <see cref="InvalidOperationException"/>
    /// if the resource is missing or contains no presets, enforcing the mandatory registry requirement.
    /// </summary>
    public static ValidateContext LoadRequiredEmbeddedRegistry()
    {
        var context = FromEmbeddedRegistry();
        if (context is null || context.KnownPresets is null || context.KnownPresets.Count == 0)
        {
            throw new InvalidOperationException("Embedded registry.v1.json is missing or contains no presets.");
        }

        return context;
    }

    private static HashSet<string> ReadIds(JsonElement root, string property)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (root.TryGetProperty(property, out var array) && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    ids.Add(item.GetString()!);
                }
            }
        }

        return ids;
    }
}
