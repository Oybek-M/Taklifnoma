using System.Text.Json.Nodes;

namespace Taklifnoma.Application.Documents;

/// <summary>Thrown when an audience would see no part of the event at all.</summary>
public sealed class AudienceEmptyException(string message = "No parts remain visible for audience")
    : Exception(message);

/// <summary>
/// Cuts an invitation document down to what one audience group may see. This is a port of the kit's
/// <c>filterForAudience</c>.
/// </summary>
public static class AudienceFilter
{
    /// <summary>
    /// Keeps only the event parts listed in <paramref name="visiblePartIds"/>. A section that points to one removed part
    /// loses that pointer; a section whose whole list of parts is removed is dropped.
    /// The input document is not changed.
    /// </summary>
    /// <exception cref="AudienceEmptyException">No part stays visible.</exception>
    public static JsonNode Apply(JsonNode doc, IReadOnlyCollection<string> visiblePartIds)
    {
        ArgumentNullException.ThrowIfNull(doc);
        ArgumentNullException.ThrowIfNull(visiblePartIds);

        var cloned = doc.DeepClone();
        var visible = new HashSet<string>(visiblePartIds, StringComparer.Ordinal);

        var parts = cloned["event"]?["parts"] as JsonArray;
        if (parts is not null)
        {
            for (var i = parts.Count - 1; i >= 0; i--)
            {
                if (!(IdOf(parts[i]) is { } id && visible.Contains(id)))
                {
                    parts.RemoveAt(i);
                }
            }
        }

        if (parts is null || parts.Count == 0)
        {
            throw new AudienceEmptyException();
        }

        var remaining = new HashSet<string>(parts.Select(IdOf).OfType<string>(), StringComparer.Ordinal);

        if (cloned["sections"] is JsonArray sections)
        {
            for (var i = sections.Count - 1; i >= 0; i--)
            {
                if (!KeepSection(sections[i] as JsonObject, remaining))
                {
                    sections.RemoveAt(i);
                }
            }
        }

        return cloned;
    }

    /// <summary>Edits the section props in place and returns false when the section has to go.</summary>
    private static bool KeepSection(JsonObject? section, HashSet<string> remaining)
    {
        if (section?["props"] is not JsonObject props)
        {
            return true;
        }

        if (props.ContainsKey("partId") && props["partId"] is not null && !(IdOf(props["partId"]) is { } partId && remaining.Contains(partId)))
        {
            props.Remove("partId");
        }

        if (props["partIds"] is JsonArray partIds && partIds.Count > 0)
        {
            var filtered = partIds.Where(p => IdOf(p) is { } id && remaining.Contains(id)).Select(p => p!.DeepClone()).ToList();
            if (filtered.Count == 0)
            {
                return false;
            }

            props["partIds"] = new JsonArray(filtered.ToArray());
        }

        return true;
    }

    private static string? IdOf(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            node = obj["id"];
        }

        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
