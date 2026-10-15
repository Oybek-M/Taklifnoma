using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Taklifnoma.Application.Documents;

/// <summary>
/// Validates an invitation document. This is a port of the kit's <c>validateDocument</c>: the same steps in the
/// same order, with the same issue codes, severities and conditions. The kit's test files are the shared contract.
/// </summary>
public static partial class DocumentValidator
{
    /// <summary>Largest accepted document, in UTF-8 bytes of its compact JSON. Mirrors the kit's MAX_DOC_BYTES.</summary>
    public const int MaxDocBytes = 262144;

    /// <summary>How many sections of one type a document may have. Mirrors the kit's SECTION_LIMITS.</summary>
    private static readonly (string Type, int Limit)[] SectionLimits =
    [
        ("hero", 1),
        ("bismillah", 1),
        ("invitation-text", 3),
        ("families", 1),
        ("countdown", 1),
        ("program", 2),
        ("venue", 3),
        ("gallery", 3),
        ("rsvp", 1),
        ("wishes", 1),
        ("contacts", 1),
        ("share", 1),
        ("footer", 1),
    ];

    [GeneratedRegex(@"(\.\d{7})\d+")]
    private static partial Regex ExtraFractionDigits();

    public static ValidationResult Validate(JsonNode doc, ValidateContext? ctx = null)
    {
        ArgumentNullException.ThrowIfNull(doc);

        // 1. Size.
        if (JsonSize.Utf8Bytes(doc) > MaxDocBytes)
        {
            return new ValidationResult(
            [
                new Issue(IssueCodes.TooLarge, IssueSeverity.Error, [], $"Document size exceeds maximum of {MaxDocBytes} bytes"),
            ]);
        }

        // 2. JSON Schema. A schema failure stops here, because the rules below assume a well-formed document.
        var schemaIssues = DocumentSchema.Validate(doc);
        if (schemaIssues.Count > 0)
        {
            return new ValidationResult(schemaIssues);
        }

        // 3. Semantic rules.
        var issues = new List<Issue>();
        CheckSemantics(doc, ctx, issues);
        return new ValidationResult(issues);
    }

    private static void CheckSemantics(JsonNode doc, ValidateContext? ctx, List<Issue> issues)
    {
        var locales = Strings(doc["locales"]);
        var defaultLocale = Str(doc["defaultLocale"]) ?? string.Empty;
        var eventNode = doc["event"];
        var parts = Objects(eventNode?["parts"]);
        var sections = Objects(doc["sections"]);

        // DOC_LOCALE_DUPLICATE
        if (locales.Count != new HashSet<string>(locales, StringComparer.Ordinal).Count)
        {
            Add(issues, IssueCodes.LocaleDuplicate, IssueSeverity.Error, ["locales"], "Duplicate locale found in locales list");
        }

        // DOC_DEFAULT_LOCALE_MISSING
        if (!locales.Contains(defaultLocale, StringComparer.Ordinal))
        {
            Add(issues, IssueCodes.DefaultLocaleMissing, IssueSeverity.Error, ["defaultLocale"], $"Default locale \"{defaultLocale}\" is not in locales list");
        }

        // DOC_ID_DUPLICATE: parts, then sections.
        var seenPartIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < parts.Count; i++)
        {
            var id = Str(parts[i]["id"]) ?? string.Empty;
            if (!seenPartIds.Add(id))
            {
                Add(issues, IssueCodes.IdDuplicate, IssueSeverity.Error, ["event", "parts", Idx(i), "id"], $"Duplicate part id \"{id}\"");
            }
        }

        var seenSectionIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < sections.Count; i++)
        {
            var id = Str(sections[i]["id"]) ?? string.Empty;
            if (!seenSectionIds.Add(id))
            {
                Add(issues, IssueCodes.IdDuplicate, IssueSeverity.Error, ["sections", Idx(i), "id"], $"Duplicate section id \"{id}\"");
            }
        }

        var validPartIds = new HashSet<string>(parts.Select(p => Str(p["id"]) ?? string.Empty), StringComparer.Ordinal);

        // DOC_PART_REF_UNKNOWN: section props partId / partIds.
        for (var i = 0; i < sections.Count; i++)
        {
            var sectionId = Str(sections[i]["id"]);
            var props = sections[i]["props"] as JsonObject;
            if (props is null)
            {
                continue;
            }

            if (Str(props["partId"]) is { } partId && !validPartIds.Contains(partId))
            {
                Add(issues, IssueCodes.PartRefUnknown, IssueSeverity.Error, ["sections", Idx(i), "props", "partId"], $"Section \"{sectionId}\" references unknown partId \"{partId}\"");
            }

            if (props["partIds"] is JsonArray partIds)
            {
                for (var j = 0; j < partIds.Count; j++)
                {
                    if (Str(partIds[j]) is { } pid && !validPartIds.Contains(pid))
                    {
                        Add(issues, IssueCodes.PartRefUnknown, IssueSeverity.Error, ["sections", Idx(i), "props", "partIds", Idx(j)], $"Section \"{sectionId}\" references unknown partId \"{pid}\"");
                    }
                }
            }
        }

        // DOC_PART_TIME_ORDER
        for (var i = 0; i < parts.Count; i++)
        {
            if (Str(parts[i]["end"]) is not { } end)
            {
                continue;
            }

            var startMs = ToUnixMilliseconds(Str(parts[i]["start"]));
            var endMs = ToUnixMilliseconds(end);

            // An unparsable time never compares as "not after" (JavaScript's NaN does the same).
            if (startMs is not null && endMs is not null && endMs <= startMs)
            {
                Add(issues, IssueCodes.PartTimeOrder, IssueSeverity.Error, ["event", "parts", Idx(i), "end"], $"Part \"{Str(parts[i]["id"])}\" end time must be after start time");
            }
        }

        // DOC_TEXT_REQUIRED_EMPTY
        void CheckRequiredText(JsonNode? text, params string[] path)
        {
            var value = (text as JsonObject)?[defaultLocale] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
            if (value is null || JsText.Trim(value).Length == 0)
            {
                Add(
                    issues,
                    IssueCodes.TextRequiredEmpty,
                    IssueSeverity.Error,
                    [.. path, defaultLocale],
                    $"Required text at {string.Join('.', path)} has empty value for default locale \"{defaultLocale}\"");
            }
        }

        CheckRequiredText(eventNode?["title"], "event", "title");

        var people = Objects(eventNode?["people"]);
        for (var i = 0; i < people.Count; i++)
        {
            CheckRequiredText(people[i]["name"], "event", "people", Idx(i), "name");
        }

        var hosts = Objects(eventNode?["hosts"]);
        for (var i = 0; i < hosts.Count; i++)
        {
            CheckRequiredText(hosts[i]["label"], "event", "hosts", Idx(i), "label");
        }

        for (var i = 0; i < parts.Count; i++)
        {
            CheckRequiredText(parts[i]["label"], "event", "parts", Idx(i), "label");
            CheckRequiredText(parts[i]["venue"]?["name"], "event", "parts", Idx(i), "venue", "name");
            CheckRequiredText(parts[i]["venue"]?["address"], "event", "parts", Idx(i), "venue", "address");
        }

        var contacts = Objects(eventNode?["contacts"]);
        for (var i = 0; i < contacts.Count; i++)
        {
            CheckRequiredText(contacts[i]["label"], "event", "contacts", Idx(i), "label");
        }

        for (var i = 0; i < sections.Count; i++)
        {
            if (Str(sections[i]["type"]) == "invitation-text")
            {
                CheckRequiredText(sections[i]["props"]?["body"], "sections", Idx(i), "props", "body");
            }
        }

        // DOC_TEXT_LOCALE_DISABLED and the binding rules (DOC_BINDING_INVALID, DOC_PART_REF_UNKNOWN), for every text.
        var enabledLocales = new HashSet<string>(locales, StringComparer.Ordinal);
        LocalizedTextWalker.ForEach(doc, (path, text) =>
        {
            foreach (var (locale, value) in text)
            {
                var textPath = path.Append(locale).ToArray();
                if (!enabledLocales.Contains(locale))
                {
                    Add(issues, IssueCodes.TextLocaleDisabled, IssueSeverity.Warning, textPath, $"Locale \"{locale}\" is disabled in document");
                }

                if (Str(value) is { } content)
                {
                    foreach (var (code, raw) in Bindings.Validate(content, validPartIds))
                    {
                        Add(issues, code, IssueSeverity.Error, textPath, $"{code}: {raw}");
                    }
                }
            }
        });

        // DOC_CONTACT_EMPTY
        for (var i = 0; i < contacts.Count; i++)
        {
            if (string.IsNullOrEmpty(Str(contacts[i]["phone"])) && string.IsNullOrEmpty(Str(contacts[i]["telegram"])))
            {
                Add(issues, IssueCodes.ContactEmpty, IssueSeverity.Error, ["event", "contacts", Idx(i)], $"Contact at index {i} has neither phone nor telegram");
            }
        }

        // DOC_SECTION_LIMIT
        var counts = new List<(string Type, int Count)>();
        foreach (var section in sections)
        {
            var type = Str(section["type"]) ?? string.Empty;
            var at = counts.FindIndex(c => c.Type == type);
            if (at < 0)
            {
                counts.Add((type, 1));
            }
            else
            {
                counts[at] = (type, counts[at].Count + 1);
            }
        }

        foreach (var (type, count) in counts)
        {
            var limit = SectionLimits.FirstOrDefault(l => l.Type == type);
            if (limit.Type is not null && count > limit.Limit)
            {
                Add(issues, IssueCodes.SectionLimit, IssueSeverity.Error, ["sections"], $"Section type \"{type}\" count ({count}) exceeds limit of {limit.Limit}");
            }
        }

        // DOC_RSVP_DISABLED
        if (eventNode?["rsvp"]?["enabled"] is JsonValue enabled && enabled.TryGetValue<bool>(out var rsvpEnabled) && !rsvpEnabled)
        {
            for (var i = 0; i < sections.Count; i++)
            {
                if (Str(sections[i]["type"]) == "rsvp")
                {
                    Add(issues, IssueCodes.RsvpDisabled, IssueSeverity.Warning, ["sections", Idx(i)], "RSVP section present while RSVP is disabled in event settings");
                }
            }
        }

        CheckRegistry(doc["theme"], ctx, issues);
    }

    /// <summary>DOC_PRESET_UNKNOWN, DOC_FONT_UNKNOWN and DOC_ORNAMENT_UNKNOWN. Each check runs only when its set is supplied.</summary>
    private static void CheckRegistry(JsonNode? theme, ValidateContext? ctx, List<Issue> issues)
    {
        if (ctx?.KnownPresets is { } presets && Str(theme?["preset"]) is { } preset && !presets.Contains(preset))
        {
            Add(issues, IssueCodes.PresetUnknown, IssueSeverity.Error, ["theme", "preset"], $"Unknown theme preset \"{preset}\"");
        }

        if (ctx?.KnownFonts is { } fonts)
        {
            var fontNodes = theme?["fonts"];
            if (Str(fontNodes?["display"]) is { } display && !fonts.Contains(display))
            {
                Add(issues, IssueCodes.FontUnknown, IssueSeverity.Error, ["theme", "fonts", "display"], $"Unknown display font \"{display}\"");
            }

            if (Str(fontNodes?["body"]) is { } body && !fonts.Contains(body))
            {
                Add(issues, IssueCodes.FontUnknown, IssueSeverity.Error, ["theme", "fonts", "body"], $"Unknown body font \"{body}\"");
            }

            if (Str(fontNodes?["script"]) is { Length: > 0 } script && !fonts.Contains(script))
            {
                Add(issues, IssueCodes.FontUnknown, IssueSeverity.Error, ["theme", "fonts", "script"], $"Unknown script font \"{script}\"");
            }
        }

        if (ctx?.KnownOrnaments is { } ornaments && Str(theme?["ornament"]) is { Length: > 0 } ornament && !ornaments.Contains(ornament))
        {
            Add(issues, IssueCodes.OrnamentUnknown, IssueSeverity.Error, ["theme", "ornament"], $"Unknown ornament \"{ornament}\"");
        }
    }

    private static void Add(List<Issue> issues, string code, string severity, string[] path, string message)
        => issues.Add(new Issue(code, severity, path, message));

    private static string Idx(int index) => index.ToString(CultureInfo.InvariantCulture);

    private static string? Str(JsonNode? node)
        => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static List<string> Strings(JsonNode? node)
        => node is JsonArray array ? array.Select(Str).OfType<string>().ToList() : [];

    private static List<JsonObject> Objects(JsonNode? node)
        => node is JsonArray array ? array.OfType<JsonObject>().ToList() : [];

    /// <summary>
    /// Parses an ISO 8601 date-time to milliseconds since the epoch, or null when it cannot be parsed.
    /// JavaScript keeps milliseconds only, so longer fractions are cut to keep the same comparison.
    /// </summary>
    private static long? ToUnixMilliseconds(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var trimmed = ExtraFractionDigits().Replace(value, "$1");
        return DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed.ToUnixTimeMilliseconds()
            : null;
    }
}
