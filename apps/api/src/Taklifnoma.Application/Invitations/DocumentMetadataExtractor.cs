using System.Globalization;
using System.Text.Json.Nodes;

namespace Taklifnoma.Application.Invitations;

public static class DocumentMetadataExtractor
{
    private static readonly TimeZoneInfo TashkentZone = ResolveTashkentZone();

    private static TimeZoneInfo ResolveTashkentZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central Asia Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone("Asia/Tashkent", TimeSpan.FromHours(5), "Tashkent Standard Time", "Tashkent Standard Time");
            }
        }
    }

    public static string DeriveTitle(JsonNode doc, string? fallbackTitle = null)
    {
        var defaultLocale = doc["defaultLocale"] is JsonValue dl && dl.TryGetValue<string>(out var l) ? l : null;
        if (!string.IsNullOrEmpty(defaultLocale))
        {
            if (doc["event"]?["title"]?[defaultLocale] is JsonValue v && v.TryGetValue<string>(out var t) && !string.IsNullOrWhiteSpace(t))
            {
                return t.Trim();
            }
        }

        if (doc["event"]?["title"] is JsonObject titleObj)
        {
            foreach (var kvp in titleObj)
            {
                if (kvp.Value is JsonValue v && v.TryGetValue<string>(out var t) && !string.IsNullOrWhiteSpace(t))
                {
                    return t.Trim();
                }
            }
        }

        return !string.IsNullOrWhiteSpace(fallbackTitle) ? fallbackTitle.Trim() : "Taklifnoma";
    }

    public static DateOnly? DeriveEventDate(JsonNode doc)
    {
        if (doc["event"]?["parts"] is JsonArray parts && parts.Count > 0 && parts[0] is JsonObject part)
        {
            if (part["start"] is JsonValue sv && sv.TryGetValue<string>(out var startStr) && !string.IsNullOrWhiteSpace(startStr))
            {
                if (DateTimeOffset.TryParse(startStr, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var startOffset))
                {
                    var inTashkent = TimeZoneInfo.ConvertTime(startOffset, TashkentZone);
                    return DateOnly.FromDateTime(inTashkent.DateTime);
                }
            }
        }

        return null;
    }

    public static string DeriveKind(JsonNode doc)
    {
        if (doc["kind"] is JsonValue kv && kv.TryGetValue<string>(out var k) && !string.IsNullOrWhiteSpace(k))
        {
            return k.Trim();
        }

        return "wedding";
    }
}
