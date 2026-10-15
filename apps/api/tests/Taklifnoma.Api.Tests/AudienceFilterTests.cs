using System.Text.Json.Nodes;
using Taklifnoma.Application.Documents;

namespace Taklifnoma.Api.Tests;

public class AudienceFilterTests
{
    private static readonly ValidateContext FullDocTestCtx = new(
        KnownFonts: new HashSet<string>(StringComparer.Ordinal) { "cormorant-garamond", "montserrat", "alex-brush" },
        KnownPresets: new HashSet<string>(StringComparer.Ordinal) { "emerald-luxury" },
        KnownOrnaments: new HashSet<string>(StringComparer.Ordinal) { "oriental-flourish" });

    private static JsonNode LoadFullDoc()
    {
        var path = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-full.json");
        return JsonNode.Parse(File.ReadAllText(path))!;
    }

    public static TheoryData<string> GetAudienceFixtureFiles()
    {
        var dir = Path.Combine(TestPaths.KitRoot, "test", "fixtures", "audience");
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f))
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetAudienceFixtureFiles))]
    public void Fixture_MatchesExpected_And_PassesValidator(string fileName)
    {
        var fixturePath = Path.Combine(TestPaths.KitRoot, "test", "fixtures", "audience", fileName);
        var fixtureNode = JsonNode.Parse(File.ReadAllText(fixturePath))!;

        var visiblePartIds = fixtureNode["visiblePartIds"]!.AsArray()
            .Select(n => n!.GetValue<string>())
            .ToList();

        var expectedNode = fixtureNode["expected"]!;

        var fullDoc = LoadFullDoc();
        var inputCopy = fullDoc.DeepClone();

        var result = AudienceFilter.Apply(fullDoc, visiblePartIds);

        // Purity check: input is not mutated
        Assert.True(JsonNode.DeepEquals(fullDoc, inputCopy), "Full doc was mutated by AudienceFilter.Apply");

        // Match expected fixture
        Assert.True(
            JsonNode.DeepEquals(result, expectedNode),
            $"Filtered document for fixture {fileName} did not match expected.\nResult:\n{result.ToJsonString()}\nExpected:\n{expectedNode.ToJsonString()}");

        // Validation check: output passes DocumentValidator with zero errors
        var valResult = DocumentValidator.Validate(result, FullDocTestCtx);
        Assert.True(valResult.Ok, $"Filtered document for {fileName} failed validation: {string.Join(", ", valResult.Issues.Select(i => i.Message))}");
        Assert.DoesNotContain(valResult.Issues, i => i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void Throws_AudienceEmptyException_When_VisiblePartIds_Empty()
    {
        var fullDoc = LoadFullDoc();
        Assert.Throws<AudienceEmptyException>(() => AudienceFilter.Apply(fullDoc, []));
    }

    [Fact]
    public void Throws_AudienceEmptyException_When_All_VisiblePartIds_Unknown()
    {
        var fullDoc = LoadFullDoc();
        Assert.Throws<AudienceEmptyException>(() => AudienceFilter.Apply(fullDoc, ["unknown-part-1", "unknown-part-2"]));
    }
}
