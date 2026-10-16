using Taklifnoma.Application.Invitations;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Services;

namespace Taklifnoma.Api.Tests;

[Trait("Category", "Db")]
public class SlugServiceTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task RandomSlugs_MatchAlphabet_AndAreUniqueAcross200Creates()
    {
        await using var context = fixture.CreateContext();
        var slugService = new SlugService(context, TimeProvider.System);

        const string allowedAlphabet = SlugService.Alphabet;
        var allowedSet = new HashSet<char>(allowedAlphabet);
        var generatedSlugs = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 200; i++)
        {
            var slug = await slugService.GenerateRandomSlugAsync(TestContext.Current.CancellationToken);

            Assert.Equal(8, slug.Length);
            Assert.All(slug, c => Assert.Contains(c, allowedSet));
            Assert.True(generatedSlugs.Add(slug), $"Generated collision for slug '{slug}' at iteration {i}");
        }

        Assert.Equal(200, generatedSlugs.Count);
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("valid-slug-123", true)]
    [InlineData("a-b", true)]
    [InlineData("12345678901234567890123456789012", true)] // 32 chars
    [InlineData("ab", false)] // too short (< 3)
    [InlineData("123456789012345678901234567890123", false)] // too long (> 32)
    [InlineData("-abc", false)] // leading hyphen
    [InlineData("abc-", false)] // trailing hyphen
    [InlineData("a--b", false)] // double hyphen
    [InlineData("invalid_char", false)] // underscore
    [InlineData("UPPERCASE", true)] // should be normalized to lowercase
    public async Task VanitySlug_FormatValidation(string slug, bool shouldBeValidFormat)
    {
        await using var context = fixture.CreateContext();
        var slugService = new SlugService(context, TimeProvider.System);

        var result = await slugService.ValidateVanitySlugAsync(slug, cancellationToken: TestContext.Current.CancellationToken);

        if (shouldBeValidFormat)
        {
            Assert.True(result.IsValid);
            Assert.Equal(slug.Trim().ToLowerInvariant(), result.NormalizedSlug);
        }
        else
        {
            Assert.False(result.IsValid);
            Assert.Equal("SLUG_INVALID_FORMAT", result.ErrorCode);
        }
    }

    [Fact]
    public async Task VanitySlug_RejectsReservedSlugs()
    {
        await using var context = fixture.CreateContext();
        var slugService = new SlugService(context, TimeProvider.System);

        var result = await slugService.ValidateVanitySlugAsync("admin", cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Equal("SLUG_RESERVED", result.ErrorCode);
    }

    [Fact]
    public async Task VanitySlug_RejectsTakenSlugs()
    {
        await using var context = fixture.CreateContext();
        var slugService = new SlugService(context, TimeProvider.System);

        var owner = new AppUser
        {
            DisplayName = "Owner",
            Email = $"u_{Guid.NewGuid():N}@test.uz",
            UserName = $"u_{Guid.NewGuid():N}@test.uz"
        };
        context.Users.Add(owner);

        var takenSlug = $"taken-{Guid.NewGuid():N}"[..20];
        context.Invitations.Add(new Invitation
        {
            Slug = takenSlug,
            Title = "Existing",
            OwnerId = owner.Id,
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await slugService.ValidateVanitySlugAsync(takenSlug, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Equal("SLUG_TAKEN", result.ErrorCode);

        // Same invitation is allowed to keep its own slug
        var ownInvitation = context.Invitations.Local.First();
        var selfResult = await slugService.ValidateVanitySlugAsync(takenSlug, currentInvitationId: ownInvitation.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(selfResult.IsValid);
    }

    [Fact]
    public async Task RetireSlug_QuarantinesFor90Days()
    {
        await using var context = fixture.CreateContext();
        var slugService = new SlugService(context, TimeProvider.System);

        var owner = new AppUser
        {
            DisplayName = "Owner",
            Email = $"u_{Guid.NewGuid():N}@test.uz",
            UserName = $"u_{Guid.NewGuid():N}@test.uz"
        };
        context.Users.Add(owner);

        var invitation = new Invitation
        {
            OwnerId = owner.Id,
            Slug = $"active-{Guid.NewGuid():N}"[..20],
            Title = "Active",
        };
        context.Invitations.Add(invitation);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var oldSlug = $"retire-{Guid.NewGuid():N}"[..20];
        await slugService.RetireSlugAsync(invitation.Id, oldSlug, TestContext.Current.CancellationToken);

        // Another invitation cannot claim it
        var result = await slugService.ValidateVanitySlugAsync(oldSlug, currentInvitationId: Guid.NewGuid(), cancellationToken: TestContext.Current.CancellationToken);
        Assert.False(result.IsValid);
        Assert.Equal("SLUG_QUARANTINED", result.ErrorCode);

        // Same invitation can claim it
        var sameResult = await slugService.ValidateVanitySlugAsync(oldSlug, currentInvitationId: invitation.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(sameResult.IsValid);
    }
}
