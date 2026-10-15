using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Api.Tests;

[Trait("Category", "Db")]
public class DatabaseTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Invitation_InsertAndReadBack_RoundtripsDraftDoc()
    {
        await using var context = fixture.CreateContext();

        var owner = new AppUser
        {
            DisplayName = "Test Owner",
            Email = $"owner_{Guid.NewGuid():N}@example.com",
            UserName = $"owner_{Guid.NewGuid():N}@example.com",
        };
        context.Users.Add(owner);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        const string draftDocJson = """{"schemaVersion":1,"kind":"wedding","title":{"uz-Latn":"Olim va Fotima"}}""";
        var invitation = new Invitation
        {
            OwnerId = owner.Id,
            Slug = $"test-slug-{Guid.NewGuid():N}",
            SlugKind = SlugKind.Random,
            Title = "Olim va Fotima nikoh to'yi",
            Kind = "wedding",
            DraftDoc = draftDocJson,
        };
        context.Invitations.Add(invitation);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var readContext = fixture.CreateContext();
        var loaded = await readContext.Invitations.FindAsync([invitation.Id], TestContext.Current.CancellationToken);

        Assert.NotNull(loaded);
        Assert.Equal(invitation.Slug, loaded.Slug);
        Assert.Equal(invitation.Title, loaded.Title);
        Assert.True(
            System.Text.Json.Nodes.JsonNode.DeepEquals(
                System.Text.Json.Nodes.JsonNode.Parse(draftDocJson),
                System.Text.Json.Nodes.JsonNode.Parse(loaded.DraftDoc)),
            "DraftDoc did not round-trip as equivalent JSON");
        Assert.Equal(owner.Id, loaded.OwnerId);
        Assert.NotEqual(default, loaded.CreatedAt);
        Assert.NotEqual(default, loaded.UpdatedAt);
    }

    [Fact]
    public async Task Slug_Uniqueness_IsCaseInsensitive()
    {
        await using var context = fixture.CreateContext();

        var owner = new AppUser
        {
            DisplayName = "Citext Owner",
            Email = $"citext_{Guid.NewGuid():N}@example.com",
            UserName = $"citext_{Guid.NewGuid():N}@example.com",
        };
        context.Users.Add(owner);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var baseSlug = $"unique-slug-{Guid.NewGuid():N}";
        var first = new Invitation
        {
            OwnerId = owner.Id,
            Slug = baseSlug.ToLowerInvariant(),
            Title = "First Invitation",
            Kind = "wedding",
        };
        context.Invitations.Add(first);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var secondContext = fixture.CreateContext();
        var duplicate = new Invitation
        {
            OwnerId = owner.Id,
            Slug = baseSlug.ToUpperInvariant(),
            Title = "Duplicate Slug Invitation",
            Kind = "wedding",
        };
        secondContext.Invitations.Add(duplicate);

        await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SoftDelete_Filter_HidesDeletedInvitation()
    {
        await using var context = fixture.CreateContext();

        var owner = new AppUser
        {
            DisplayName = "SoftDelete Owner",
            Email = $"softdel_{Guid.NewGuid():N}@example.com",
            UserName = $"softdel_{Guid.NewGuid():N}@example.com",
        };
        context.Users.Add(owner);

        var invitation = new Invitation
        {
            OwnerId = owner.Id,
            Slug = $"soft-del-{Guid.NewGuid():N}",
            Title = "Soft Delete Test",
            Kind = "wedding",
        };
        context.Invitations.Add(invitation);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Remove the invitation - interceptor soft deletes it
        context.Invitations.Remove(invitation);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var readContext = fixture.CreateContext();
        var visible = await readContext.Invitations.FirstOrDefaultAsync(i => i.Id == invitation.Id, TestContext.Current.CancellationToken);
        Assert.Null(visible);

        var raw = await readContext.Invitations.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == invitation.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(raw);
        Assert.NotNull(raw.DeletedAt);
    }

    [Fact]
    public async Task AuditEvent_IsAppendOnly_ModifyingThrows()
    {
        await using var context = fixture.CreateContext();

        var audit = new AuditEvent
        {
            Action = "test.create",
            ResourceType = "invitation",
            Outcome = "success",
            Data = """{"detail":"created"}""",
        };
        context.AuditEvents.Add(audit);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        audit.Action = "test.modified";
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));
        Assert.Contains("append-only", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HealthCheckReady_Returns200()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", fixture.ConnectionString);
        });

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Healthy", content);
    }
}
