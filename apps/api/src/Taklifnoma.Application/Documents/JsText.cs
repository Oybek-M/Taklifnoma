namespace Taklifnoma.Application.Documents;

/// <summary>JavaScript string helpers whose results differ from the .NET ones.</summary>
internal static class JsText
{
    /// <summary>
    /// <c>String.prototype.trim</c>. JavaScript counts U+FEFF as white space and U+0085 as not,
    /// while <see cref="char.IsWhiteSpace(char)"/> does the opposite.
    /// </summary>
    public static string Trim(string value)
    {
        var start = 0;
        var end = value.Length;
        while (start < end && IsWhiteSpace(value[start]))
        {
            start++;
        }

        while (end > start && IsWhiteSpace(value[end - 1]))
        {
            end--;
        }

        return value[start..end];
    }

    private static bool IsWhiteSpace(char c) => c switch
    {
        '\t' or '\n' or '\v' or '\f' or '\r' or ' ' or '\u00A0' or '\u1680' or '\u2028' or '\u2029'
            or '\u202F' or '\u205F' or '\u3000' or '\uFEFF' => true,
        >= '\u2000' and <= '\u200A' => true,
        _ => false,
    };
}
