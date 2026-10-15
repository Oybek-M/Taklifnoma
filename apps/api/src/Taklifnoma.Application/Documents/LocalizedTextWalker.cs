using System.Text.Json.Nodes;

namespace Taklifnoma.Application.Documents;

/// <summary>Port of the kit's <c>walk.ts</c>: visits every localized text object in a document.</summary>
internal static class LocalizedTextWalker
{
    private static readonly HashSet<string> Locales = new(StringComparer.Ordinal) { "uz-Latn", "uz-Cyrl", "ru", "en" };

    /// <summary>A localized text is a non-empty object whose keys are all known locales and whose values are all strings.</summary>
    public static bool IsLocalizedText(JsonNode? node)
    {
        if (node is not JsonObject obj || obj.Count == 0)
        {
            return false;
        }

        foreach (var (key, value) in obj)
        {
            if (!Locales.Contains(key) || value is not JsonValue jsonValue || !jsonValue.TryGetValue<string>(out _))
            {
                return false;
            }
        }

        return true;
    }

    public static void ForEach(JsonNode? root, Action<List<string>, JsonObject> callback)
    {
        Walk(root, [], callback);
    }

    private static void Walk(JsonNode? current, List<string> path, Action<List<string>, JsonObject> callback)
    {
        switch (current)
        {
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    Walk(array[i], [.. path, i.ToString(System.Globalization.CultureInfo.InvariantCulture)], callback);
                }

                break;

            case JsonObject obj when IsLocalizedText(obj):
                callback(path, obj);
                break;

            case JsonObject obj:
                foreach (var (key, value) in obj)
                {
                    Walk(value, [.. path, key], callback);
                }

                break;
        }
    }
}
