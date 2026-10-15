using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace Taklifnoma.Application.Documents;

/// <summary>Loads the kit's JSON Schema from the embedded resource and evaluates documents against it.</summary>
internal static class DocumentSchema
{
    private const string ResourceSuffix = "invitation-document.v1.schema.json";

    private static readonly Lazy<JsonSchema> Schema = new(Load);

    private static readonly EvaluationOptions Options = new()
    {
        OutputFormat = OutputFormat.List,

        // "format" is an annotation by default in draft 2020-12. The kit's schema relies on it, so assert it.
        RequireFormatValidation = true,
    };

    /// <summary>Returns one issue per failed schema keyword, with the instance path of the failing value.</summary>
    public static List<Issue> Validate(JsonNode doc)
    {
        var element = JsonSerializer.SerializeToElement(doc);
        var results = Schema.Value.Evaluate(element, Options);

        var issues = new List<Issue>();
        if (results.IsValid)
        {
            return issues;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        Collect(results, issues, seen);

        if (issues.Count == 0)
        {
            issues.Add(new Issue(IssueCodes.Schema, IssueSeverity.Error, [], "The document does not match the schema."));
        }

        return issues;
    }

    private static void Collect(EvaluationResults results, List<Issue> issues, HashSet<string> seen)
    {
        if (results.Errors is { Count: > 0 } errors)
        {
            var path = ToPath(results.InstanceLocation.ToString());
            foreach (var (keyword, message) in errors)
            {
                var text = $"{keyword}: {message}";
                if (seen.Add(string.Join('/', path) + "|" + text))
                {
                    issues.Add(new Issue(IssueCodes.Schema, IssueSeverity.Error, path, text));
                }
            }
        }

        if (results.Details is { } details)
        {
            foreach (var detail in details)
            {
                Collect(detail, issues, seen);
            }
        }
    }

    /// <summary>Converts a JSON Pointer ("/event/parts/0/id") into its segments.</summary>
    private static string[] ToPath(string pointer)
    {
        if (pointer.Length == 0)
        {
            return [];
        }

        return pointer.TrimStart('/')
            .Split('/')
            .Select(segment => segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
            .ToArray();
    }

    private static JsonSchema Load()
    {
        var assembly = typeof(DocumentSchema).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(ResourceSuffix, StringComparison.Ordinal));

        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return JsonSchema.FromText(reader.ReadToEnd());
    }
}
