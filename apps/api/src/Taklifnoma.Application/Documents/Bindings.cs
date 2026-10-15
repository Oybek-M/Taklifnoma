using System.Text.RegularExpressions;

namespace Taklifnoma.Application.Documents;

/// <summary>
/// Port of the kit's <c>bindings.ts</c>: checks the <c>{...}</c> placeholders inside localized texts.
/// The regular expressions use only ASCII classes and anchor with \z, so they match the JavaScript ones.
/// </summary>
internal static partial class Bindings
{
    private static readonly HashSet<string> PersonRoles = new(StringComparer.Ordinal) { "groom", "bride", "celebrant", "child", "other" };
    private static readonly HashSet<string> HostSides = new(StringComparer.Ordinal) { "groom", "bride", "host" };
    private static readonly HashSet<string> PartProps = new(StringComparer.Ordinal) { "label", "start", "end", "venue", "address" };
    private static readonly HashSet<string> Formats = new(StringComparer.Ordinal) { "date", "time", "weekday", "datetime" };

    [GeneratedRegex(@"\{[^{}\n]{0,64}\}")]
    private static partial Regex Candidate();

    [GeneratedRegex(@"^part\.[a-z][a-z0-9-]{0,23}\.(start|end)\z")]
    private static partial Regex PartTimePath();

    [GeneratedRegex(@"^[a-z][a-z0-9-]{0,23}\z")]
    private static partial Regex LocalId();

    /// <summary>Returns the issues of one text as (code, raw) pairs, in the order the kit reports them.</summary>
    public static List<(string Code, string Raw)> Validate(string text, IReadOnlySet<string> partIds)
    {
        var issues = new List<(string, string)>();
        var matches = Candidate().Matches(text);

        foreach (var index in FindUnbalancedBraces(text, matches))
        {
            var raw = text.Substring(index, Math.Min(text.Length, index + 65) - index);
            issues.Add((IssueCodes.BindingInvalid, raw));
        }

        foreach (Match match in matches)
        {
            var raw = match.Value;
            var path = ParseCandidate(raw);
            if (path is null)
            {
                issues.Add((IssueCodes.BindingInvalid, raw));
                continue;
            }

            if (path.StartsWith("part.", StringComparison.Ordinal))
            {
                var partId = path.Split('.')[1];
                if (partId.Length > 0 && !partIds.Contains(partId))
                {
                    issues.Add((IssueCodes.PartRefUnknown, raw));
                }
            }
        }

        return issues;
    }

    /// <summary>Returns the binding path when the candidate is a well-formed binding, otherwise null.</summary>
    internal static string? ParseCandidate(string candidate)
    {
        if (!candidate.StartsWith('{') || !candidate.EndsWith('}'))
        {
            return null;
        }

        var inner = candidate[1..^1];
        if (inner.Length == 0)
        {
            return null;
        }

        var parts = inner.Split('|');
        if (parts.Length > 2)
        {
            return null;
        }

        var path = parts[0];
        if (parts.Length == 2)
        {
            if (!Formats.Contains(parts[1]))
            {
                return null;
            }

            if (path != "date" && !PartTimePath().IsMatch(path))
            {
                return null;
            }
        }

        if (path is "guest" or "date" or "event.title")
        {
            return path;
        }

        if (path.StartsWith("people.", StringComparison.Ordinal))
        {
            return PersonRoles.Contains(path["people.".Length..]) ? path : null;
        }

        if (path.StartsWith("hosts.", StringComparison.Ordinal))
        {
            return HostSides.Contains(path["hosts.".Length..]) ? path : null;
        }

        if (path.StartsWith("part.", StringComparison.Ordinal))
        {
            var segments = path["part.".Length..].Split('.');
            if (segments.Length != 2)
            {
                return null;
            }

            var (partId, prop) = (segments[0], segments[1]);
            if (partId.Length == 0 || prop.Length == 0 || !LocalId().IsMatch(partId) || !PartProps.Contains(prop))
            {
                return null;
            }

            return path;
        }

        return null;
    }

    private static List<int> FindUnbalancedBraces(string text, MatchCollection matches)
    {
        var inCandidate = new bool[text.Length];
        foreach (Match match in matches)
        {
            for (var i = match.Index; i < match.Index + match.Length; i++)
            {
                inCandidate[i] = true;
            }
        }

        var unbalanced = new List<int>();
        for (var i = 0; i < text.Length; i++)
        {
            if ((text[i] == '{' || text[i] == '}') && !inCandidate[i])
            {
                unbalanced.Add(i);
            }
        }

        return unbalanced;
    }
}
