namespace Taklifnoma.Application.Documents;

/// <summary>The codes a document can be rejected or warned with. They are identical to the kit's <c>ISSUE_CODES</c>.</summary>
public static class IssueCodes
{
    public const string TooLarge = "DOC_TOO_LARGE";
    public const string Schema = "DOC_SCHEMA";
    public const string LocaleDuplicate = "DOC_LOCALE_DUPLICATE";
    public const string DefaultLocaleMissing = "DOC_DEFAULT_LOCALE_MISSING";
    public const string IdDuplicate = "DOC_ID_DUPLICATE";
    public const string PartRefUnknown = "DOC_PART_REF_UNKNOWN";
    public const string PartTimeOrder = "DOC_PART_TIME_ORDER";
    public const string TextRequiredEmpty = "DOC_TEXT_REQUIRED_EMPTY";
    public const string TextLocaleDisabled = "DOC_TEXT_LOCALE_DISABLED";
    public const string BindingInvalid = "DOC_BINDING_INVALID";
    public const string ContactEmpty = "DOC_CONTACT_EMPTY";
    public const string SectionLimit = "DOC_SECTION_LIMIT";
    public const string RsvpDisabled = "DOC_RSVP_DISABLED";
    public const string FontUnknown = "DOC_FONT_UNKNOWN";
    public const string PresetUnknown = "DOC_PRESET_UNKNOWN";
    public const string OrnamentUnknown = "DOC_ORNAMENT_UNKNOWN";
}

public static class IssueSeverity
{
    public const string Error = "error";
    public const string Warning = "warning";
}

/// <param name="Code">One of <see cref="IssueCodes"/>.</param>
/// <param name="Severity">"error" or "warning". Only errors make a document invalid.</param>
/// <param name="Path">Location in the document. Array indexes are written as decimal strings.</param>
/// <param name="Message">Human-readable English description.</param>
public sealed record Issue(string Code, string Severity, string[] Path, string Message);

public sealed record ValidationResult(IReadOnlyList<Issue> Issues)
{
    /// <summary>True when no issue has the "error" severity.</summary>
    public bool Ok => !Issues.Any(i => i.Severity == IssueSeverity.Error);
}
