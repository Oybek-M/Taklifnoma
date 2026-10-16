using Taklifnoma.Application.Documents;

namespace Taklifnoma.Api.Tests;

public class RegistryTests
{
    [Fact]
    public void FromEmbeddedRegistry_LoadsExpectedFourPresets()
    {
        var context = ValidateContext.LoadRequiredEmbeddedRegistry();

        Assert.NotNull(context);
        Assert.NotNull(context.KnownPresets);
        Assert.Equal(4, context.KnownPresets.Count);

        Assert.Contains("anor", context.KnownPresets);
        Assert.Contains("oltin-islimi", context.KnownPresets);
        Assert.Contains("rishton-zangori", context.KnownPresets);
        Assert.Contains("zamonaviy", context.KnownPresets);

        Assert.NotNull(context.KnownFonts);
        Assert.Contains("cormorant-garamond", context.KnownFonts);
        Assert.Contains("inter", context.KnownFonts);

        Assert.NotNull(context.KnownOrnaments);
        Assert.Contains("girih-1", context.KnownOrnaments);
        Assert.Contains("islimi-1", context.KnownOrnaments);
    }
}
