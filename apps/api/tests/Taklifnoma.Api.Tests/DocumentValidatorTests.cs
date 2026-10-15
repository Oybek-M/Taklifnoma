using System.Text.Json.Nodes;
using Taklifnoma.Application.Documents;

namespace Taklifnoma.Api.Tests;

public class DocumentValidatorTests
{
    private static readonly ValidateContext InvalidTestCtx = new(
        KnownFonts: new HashSet<string>(StringComparer.Ordinal) { "playfair", "inter", "cormorant-garamond", "montserrat", "alex-brush" },
        KnownPresets: new HashSet<string>(StringComparer.Ordinal) { "classic-gold", "emerald-luxury" },
        KnownOrnaments: new HashSet<string>(StringComparer.Ordinal) { "oriental-flourish" });

    private static readonly ValidateContext FullGoldenTestCtx = new(
        KnownFonts: new HashSet<string>(StringComparer.Ordinal) { "cormorant-garamond", "montserrat", "alex-brush" },
        KnownPresets: new HashSet<string>(StringComparer.Ordinal) { "emerald-luxury" },
        KnownOrnaments: new HashSet<string>(StringComparer.Ordinal) { "oriental-flourish" });

    [Fact]
    public void MinimalGoldenDocument_IsValid()
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-minimal.json");
        var jsonText = File.ReadAllText(filePath);
        var docNode = JsonNode.Parse(jsonText)!;

        var result = DocumentValidator.Validate(docNode);

        Assert.True(result.Ok, $"Minimal golden document failed validation: {string.Join(", ", result.Issues.Select(i => i.Message))}");
        Assert.DoesNotContain(result.Issues, i => i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void FullGoldenDocument_IsValid()
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-full.json");
        var jsonText = File.ReadAllText(filePath);
        var docNode = JsonNode.Parse(jsonText)!;

        var result = DocumentValidator.Validate(docNode, FullGoldenTestCtx);

        Assert.True(result.Ok, $"Full golden document failed validation: {string.Join(", ", result.Issues.Select(i => i.Message))}");
        Assert.DoesNotContain(result.Issues, i => i.Severity == IssueSeverity.Error);
    }

    public static TheoryData<string> GetInvalidFixtureFiles()
    {
        var dir = Path.Combine(TestPaths.KitRoot, "test", "invalid");
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f))
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GetInvalidFixtureFiles))]
    public void InvalidDocument_RejectsWithExpectedCodes(string fileName)
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "invalid", fileName);
        var jsonText = File.ReadAllText(filePath);
        var root = JsonNode.Parse(jsonText)!;

        var expectedCodes = root["expect"]!.AsArray()
            .Select(node => node!.GetValue<string>())
            .ToList();

        var docNode = root["doc"]!;
        var result = DocumentValidator.Validate(docNode, InvalidTestCtx);

        Assert.False(result.Ok, $"Expected document in {fileName} to be invalid, but validation passed.");

        var actualCodes = result.Issues.Select(i => i.Code).ToList();
        foreach (var expected in expectedCodes)
        {
            Assert.Contains(expected, actualCodes);
        }
    }
}
