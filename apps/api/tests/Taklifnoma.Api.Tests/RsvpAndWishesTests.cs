#pragma warning disable xUnit1051

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taklifnoma.Api.Middleware;
using Taklifnoma.Api.Models;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Rsvp;
using Taklifnoma.Application.Wishes;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Api.Tests;

public class SettableTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = initialUtcNow.ToUniversalTime();

    public void SetUtcNow(DateTimeOffset utcNow) => _utcNow = utcNow.ToUniversalTime();

    public void Advance(TimeSpan delta) => _utcNow += delta;

    public override DateTimeOffset GetUtcNow() => _utcNow.ToUniversalTime();
}

[Trait("Category", "Db")]
public class RsvpAndWishesTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private const string AdminEmail = "admin@taklifnoma.uz";
    private const string AdminPassword = "AdminPassword123";

    private WebApplicationFactory<Program> CreateFactory(
        SettableTimeProvider? timeProvider = null,
        Action<IWebHostBuilder>? configure = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", fixture.ConnectionString);
            builder.UseSetting("Seed:AdminEmail", AdminEmail);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
            builder.UseSetting("Auth:AllowSignup", "true");
            builder.UseSetting("Public:BaseUrl", "http://localhost:3000");
            builder.UseSetting("Security:IpHashKey", "test-fixed-ip-hash-secret-key-32-chars-long!");

            if (timeProvider != null)
            {
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton<TimeProvider>(timeProvider);
                });
            }

            configure?.Invoke(builder);
        });
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        object? body = null,
        string? csrf = "1",
        string? editToken = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (csrf != null)
        {
            request.Headers.Add(CsrfProtectionMiddleware.HeaderName, csrf);
        }

        if (editToken != null)
        {
            request.Headers.Add("X-Rsvp-Token", editToken);
        }

        return request;
    }

    private static async Task<HttpClient> CreateAdminClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var loginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword));
        var loginRes = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        return client;
    }

    private static async Task<HttpClient> CreateUserClientAsync(WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var signupReq = CreateRequest(HttpMethod.Post, "/api/auth/signup", new SignupRequest(email, password, "Test User", "uz"));
        var signupRes = await client.SendAsync(signupReq);
        Assert.Equal(HttpStatusCode.OK, signupRes.StatusCode);
        return client;
    }

    private static JsonNode GetValidDocWithRsvpAndWishes(
        string title = "Olim va Fotima to'yi",
        string? deadline = null,
        int maxParty = 5,
        bool askPhone = true,
        string wishesModeration = "pre")
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-minimal.json");
        var jsonText = File.ReadAllText(filePath);
        var doc = JsonNode.Parse(jsonText)!;

        doc["event"]!["title"]!["uz-Latn"] = title;
        doc["theme"]!["preset"] = "anor";
        doc["theme"]!["fonts"]!["display"] = "cormorant-garamond";
        doc["theme"]!["fonts"]!["body"] = "inter";

        var rsvpConfig = new JsonObject
        {
            ["enabled"] = true,
            ["maxParty"] = maxParty,
            ["perPart"] = true,
            ["askPhone"] = askPhone
        };
        if (deadline != null)
        {
            rsvpConfig["deadline"] = deadline;
        }

        doc["event"]!["rsvp"] = rsvpConfig;

        var sections = doc["sections"]!.AsArray();
        sections.Add(new JsonObject
        {
            ["id"] = "sec-rsvp",
            ["type"] = "rsvp",
            ["variant"] = "form",
            ["visible"] = true,
            ["props"] = new JsonObject()
        });

        sections.Add(new JsonObject
        {
            ["id"] = "sec-wishes",
            ["type"] = "wishes",
            ["variant"] = "wall",
            ["visible"] = true,
            ["props"] = new JsonObject
            {
                ["moderation"] = wishesModeration,
                ["allowPrivate"] = true
            }
        });

        return doc;
    }

    private static async Task<(Guid InvitationId, string Slug)> CreateAndPublishInvitationAsync(
        HttpClient client,
        JsonNode doc,
        string? customSlug = null)
    {
        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Test Wedding", customSlug, doc));
        var createRes = await client.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>();
        Assert.NotNull(created);

        var publishReq = CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(created.DraftRevision));
        var publishRes = await client.SendAsync(publishReq);
        Assert.Equal(HttpStatusCode.OK, publishRes.StatusCode);

        return (created.Id, created.Slug);
    }

    [Fact]
    public async Task Rsvp_HappyPath_StoredWithIpHash_NoRawIpInRow()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Happy Path Wedding");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var rsvpBody = new SubmitRsvpRequest(
            Name: "Ali Valiyev",
            Attending: "yes",
            PartySize: 2,
            Parts: ["tuy"],
            Phone: "+998901234567",
            Note: "Baxtli bo'linglar!"
        );

        var response = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", rsvpBody);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<RsvpSubmitResponse>();
        Assert.NotNull(content);
        Assert.NotEqual(Guid.Empty, content.Id);
        Assert.False(string.IsNullOrWhiteSpace(content.EditToken));

        await using var db = fixture.CreateContext();
        var stored = await db.Rsvps.FirstOrDefaultAsync(r => r.Id == content.Id);
        Assert.NotNull(stored);
        Assert.Equal("Ali Valiyev", stored.Name);
        Assert.Equal(RsvpAnswer.Yes, stored.Attending);
        Assert.Equal(2, stored.PartySize);
        Assert.Equal("+998901234567", stored.Phone);
        Assert.Equal("Baxtli bo'linglar!", stored.Note);

        // Verify IpHash is a 64-character hex string and NOT a raw IP address
        Assert.Equal(64, stored.IpHash.Length);
        Assert.DoesNotContain(".", stored.IpHash);
        Assert.DoesNotContain(":", stored.IpHash);

        // Verify EditTokenHash is stored and matches SHA-256 of the returned editToken
        var expectedTokenHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(content.EditToken)));
        Assert.Equal(expectedTokenHash, stored.EditTokenHash);
    }

    [Fact]
    public async Task Rsvp_PartySizeAboveLimit_Returns422()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Party Limit Test", maxParty: 4);
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var rsvpBody = new SubmitRsvpRequest(
            Name: "G'ani",
            Attending: "yes",
            PartySize: 5
        );

        var response = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", rsvpBody);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("RSVP_PARTY_TOO_LARGE", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Rsvp_MaxPartyFromGroup_OverridesSection()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Group MaxParty Test", maxParty: 5);
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        // Create group with maxParty = 2
        await using (var db = fixture.CreateContext())
        {
            db.InvitationGroups.Add(new InvitationGroup
            {
                InvitationId = invId,
                Token = "grpmax2",
                Name = "Cheklangan guruh",
                MaxParty = 2,
                PartIds = ["tuy"],
                IsDefault = false
            });
            await db.SaveChangesAsync();
        }

        var publicClient = factory.CreateClient();

        // partySize 3 with group -> rejected with 422
        var req3 = new SubmitRsvpRequest("Jasur", "yes", PartySize: 3);
        var res3 = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp?g=grpmax2", req3);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res3.StatusCode);

        // partySize 2 with group -> accepted with 201
        var req2 = new SubmitRsvpRequest("Jasur", "yes", PartySize: 2);
        var res2 = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp?g=grpmax2", req2);
        Assert.Equal(HttpStatusCode.Created, res2.StatusCode);
    }

    [Fact]
    public async Task Rsvp_AfterDeadline_Returns410()
    {
        var initialTime = new DateTimeOffset(2026, 11, 10, 10, 0, 0, TimeSpan.FromHours(5));
        var timeProvider = new SettableTimeProvider(initialTime);

        using var factory = CreateFactory(timeProvider);
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Deadline Test", deadline: "2026-11-15");
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var rsvpBody = new SubmitRsvpRequest("Sardor", "yes", PartySize: 1);

        // Before deadline: 201
        var beforeRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", rsvpBody);
        Assert.Equal(HttpStatusCode.Created, beforeRes.StatusCode);

        // Advance past deadline (end of 2026-11-15 Tashkent time = 2026-11-16 00:00:00 Tashkent time)
        timeProvider.SetUtcNow(new DateTimeOffset(2026, 11, 16, 1, 0, 0, TimeSpan.FromHours(5)).ToUniversalTime());

        // After deadline: 410 RSVP_CLOSED
        var afterRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", rsvpBody);
        Assert.Equal(HttpStatusCode.Gone, afterRes.StatusCode);

        var problem = await afterRes.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("RSVP_CLOSED", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Rsvp_EditWithRightToken_Works_WrongToken_Returns404()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Edit Token Test");
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var createReq = new SubmitRsvpRequest("Otabek", "maybe", PartySize: 1);
        var createRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        var created = await createRes.Content.ReadFromJsonAsync<RsvpSubmitResponse>();
        Assert.NotNull(created);

        // PUT with wrong token -> 404
        var updateBody = new SubmitRsvpRequest("Otabek Yangi", "yes", PartySize: 2);
        var wrongReq = CreateRequest(HttpMethod.Put, $"/api/public/rsvp/{created.Id}", updateBody, csrf: null, editToken: "wrong-token-abc");
        var wrongRes = await publicClient.SendAsync(wrongReq);
        Assert.Equal(HttpStatusCode.NotFound, wrongRes.StatusCode);

        // PUT without token -> 404
        var noTokenReq = CreateRequest(HttpMethod.Put, $"/api/public/rsvp/{created.Id}", updateBody, csrf: null, editToken: null);
        var noTokenRes = await publicClient.SendAsync(noTokenReq);
        Assert.Equal(HttpStatusCode.NotFound, noTokenRes.StatusCode);

        // PUT with right token -> 200
        var rightReq = CreateRequest(HttpMethod.Put, $"/api/public/rsvp/{created.Id}", updateBody, csrf: null, editToken: created.EditToken);
        var rightRes = await publicClient.SendAsync(rightReq);
        Assert.Equal(HttpStatusCode.OK, rightRes.StatusCode);

        await using var db = fixture.CreateContext();
        var updated = await db.Rsvps.FirstOrDefaultAsync(r => r.Id == created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Otabek Yangi", updated.Name);
        Assert.Equal(RsvpAnswer.Yes, updated.Attending);
        Assert.Equal(2, updated.PartySize);
    }

    [Fact]
    public async Task Rsvp_Honeypot_Returns202_AndNothingStored()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Honeypot Test");
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var rsvpBody = new SubmitRsvpRequest(
            Name: "Spam Bot",
            Attending: "yes",
            PartySize: 1,
            Website: "http://spam.example.com"
        );

        var response = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", rsvpBody);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<RsvpSubmitResponse>();
        Assert.NotNull(content);

        await using var db = fixture.CreateContext();
        var stored = await db.Rsvps.FirstOrDefaultAsync(r => r.Name == "Spam Bot");
        Assert.Null(stored);
    }

    [Fact]
    public async Task Rsvp_RateLimit_Returns429()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Rate Limit Test");
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();

        // 5 requests allowed
        for (var i = 0; i < 5; i++)
        {
            var req = new SubmitRsvpRequest($"Mehmon {i}", "yes", 1);
            var res = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", req);
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        }

        // 6th request from same IP and slug -> 429
        var limitReq = new SubmitRsvpRequest("Mehmon 6", "yes", 1);
        var limitRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", limitReq);
        Assert.Equal(HttpStatusCode.TooManyRequests, limitRes.StatusCode);
        Assert.True(limitRes.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Rsvp_TextPlain_Returns415()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Content-Type Test");
        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var textContent = new StringContent("{\"name\":\"Test\"}", Encoding.UTF8, "text/plain");

        var response = await publicClient.PostAsync($"/api/public/invitations/{slug}/rsvp", textContent);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Rsvp_NoRsvpSection_Returns404()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        // Document without rsvp section
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-minimal.json");
        var jsonText = File.ReadAllText(filePath);
        var doc = JsonNode.Parse(jsonText)!;
        doc["theme"]!["preset"] = "anor";
        doc["theme"]!["fonts"]!["display"] = "cormorant-garamond";
        doc["theme"]!["fonts"]!["body"] = "inter";

        var (_, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var req = new SubmitRsvpRequest("Test", "yes", 1);
        var res = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/rsvp", req);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Rsvp_NotPublished_Returns404()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Draft Only");
        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Draft Title", null, doc));
        var createRes = await adminClient.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>();
        Assert.NotNull(created);

        // Do not publish
        var publicClient = factory.CreateClient();
        var req = new SubmitRsvpRequest("Test", "yes", 1);
        var res = await publicClient.PostAsJsonAsync($"/api/public/invitations/{created.Slug}/rsvp", req);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Wishes_ModerationOn_PendingUntilApproved()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        // Wishes with moderation = pre
        var doc = GetValidDocWithRsvpAndWishes("Wishes Pre-Mod", wishesModeration: "pre");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();

        // 1. Submit wish
        var wishBody = new SubmitWishRequest("Dilshod", "To'yingiz muborak bo'lsin!");
        var postRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/wishes", wishBody);
        Assert.Equal(HttpStatusCode.Created, postRes.StatusCode);
        var postContent = await postRes.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(postContent);
        Assert.Equal("Pending", postContent["status"]?.ToString());
        var wishId = Guid.Parse(postContent["id"]!.ToString());

        // 2. Public list should NOT include Pending wish
        var listRes1 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes");
        Assert.NotNull(listRes1);
        Assert.DoesNotContain(listRes1.Items, w => w.Id == wishId);

        // 3. Owner approves the wish
        var patchReq = CreateRequest(HttpMethod.Patch, $"/api/invitations/{invId}/wishes/{wishId}", new UpdateWishStatusRequest("Approved"));
        var patchRes = await adminClient.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // 4. Public list now INCLUDES the wish
        var listRes2 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes");
        Assert.NotNull(listRes2);
        Assert.Contains(listRes2.Items, w => w.Id == wishId);
    }

    [Fact]
    public async Task Wishes_Private_NeverPublic()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Private Wishes", wishesModeration: "post");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var wishBody = new SubmitWishRequest("Maxfiy Mehmon", "Faqat sizlar uchun tabrik", IsPrivate: true);
        var postRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/wishes", wishBody);
        Assert.Equal(HttpStatusCode.Created, postRes.StatusCode);
        var postContent = await postRes.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(postContent);
        var wishId = Guid.Parse(postContent["id"]!.ToString());

        // Public list does not show private wish
        var listRes = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes");
        Assert.NotNull(listRes);
        Assert.DoesNotContain(listRes.Items, w => w.Id == wishId);

        // Owner endpoint DOES show private wish
        var ownerReq = CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/wishes");
        var ownerRes = await adminClient.SendAsync(ownerReq);
        Assert.Equal(HttpStatusCode.OK, ownerRes.StatusCode);
        var ownerWishes = await ownerRes.Content.ReadFromJsonAsync<List<OwnerWishDto>>();
        Assert.NotNull(ownerWishes);
        var found = ownerWishes.FirstOrDefault(w => w.Id == wishId);
        Assert.NotNull(found);
        Assert.True(found.IsPrivate);
    }

    [Fact]
    public async Task Wishes_Paging_ReturnsNoDuplicatesAcrossPages()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Paging Wishes", wishesModeration: "post");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        // Add 25 wishes directly to DB
        await using (var db = fixture.CreateContext())
        {
            var baseTime = DateTimeOffset.UtcNow.AddMinutes(-50);
            for (var i = 0; i < 25; i++)
            {
                db.Wishes.Add(new Wish
                {
                    InvitationId = invId,
                    Name = $"Mehmon {i + 1:D2}",
                    Message = $"Tabrik matni {i + 1}",
                    Status = WishStatus.Approved,
                    IsPrivate = false,
                    IpHash = "testhash",
                    CreatedAt = baseTime.AddMinutes(i)
                });
            }
            await db.SaveChangesAsync();
        }

        var publicClient = factory.CreateClient();

        // Page 1: 10 items
        var page1 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes?limit=10");
        Assert.NotNull(page1);
        Assert.Equal(10, page1.Items.Count);
        Assert.NotNull(page1.NextCursor);

        // Page 2: 10 items
        var page2 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes?cursor={Uri.EscapeDataString(page1.NextCursor)}&limit=10");
        Assert.NotNull(page2);
        Assert.Equal(10, page2.Items.Count);
        Assert.NotNull(page2.NextCursor);

        // Page 3: 5 items
        var page3 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes?cursor={Uri.EscapeDataString(page2.NextCursor)}&limit=10");
        Assert.NotNull(page3);
        Assert.Equal(5, page3.Items.Count);
        Assert.Null(page3.NextCursor);

        // Verify all 25 items are unique
        var allIds = page1.Items.Concat(page2.Items).Concat(page3.Items).Select(w => w.Id).ToList();
        Assert.Equal(25, allIds.Count);
        Assert.Equal(25, allIds.Distinct().Count());
    }

    [Fact]
    public async Task Wishes_Hide_RemovesFromPublicList()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Hide Wishes", wishesModeration: "post");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        var publicClient = factory.CreateClient();
        var postRes = await publicClient.PostAsJsonAsync($"/api/public/invitations/{slug}/wishes", new SubmitWishRequest("Nodir", "Salom!"));
        Assert.Equal(HttpStatusCode.Created, postRes.StatusCode);
        var postContent = await postRes.Content.ReadFromJsonAsync<JsonObject>();
        var wishId = Guid.Parse(postContent!["id"]!.ToString());

        // Check visible
        var list1 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes");
        Assert.NotNull(list1);
        Assert.Contains(list1.Items, w => w.Id == wishId);

        // Owner hides it
        var patchReq = CreateRequest(HttpMethod.Patch, $"/api/invitations/{invId}/wishes/{wishId}", new UpdateWishStatusRequest("Hidden"));
        var patchRes = await adminClient.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // Removed from public list
        var list2 = await publicClient.GetFromJsonAsync<PublicWishesListResponse>($"/api/public/invitations/{slug}/wishes");
        Assert.NotNull(list2);
        Assert.DoesNotContain(list2.Items, w => w.Id == wishId);
    }

    [Fact]
    public async Task Owner_Totals_CorrectlyCalculated()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Totals Test");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        await using (var db = fixture.CreateContext())
        {
            db.Rsvps.AddRange(
                new Rsvp { InvitationId = invId, Name = "Yes 1", Attending = RsvpAnswer.Yes, PartySize = 2, IpHash = "h" },
                new Rsvp { InvitationId = invId, Name = "Yes 2", Attending = RsvpAnswer.Yes, PartySize = 3, IpHash = "h" },
                new Rsvp { InvitationId = invId, Name = "No 1", Attending = RsvpAnswer.No, PartySize = 1, IpHash = "h" },
                new Rsvp { InvitationId = invId, Name = "Maybe 1", Attending = RsvpAnswer.Maybe, PartySize = 4, IpHash = "h" }
            );
            await db.SaveChangesAsync();
        }

        var getReq = CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps");
        var getRes = await adminClient.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var list = await getRes.Content.ReadFromJsonAsync<RsvpListResponse>();
        Assert.NotNull(list);
        Assert.Equal(4, list.Items.Count);
        Assert.Equal(2, list.Totals.Yes);
        Assert.Equal(1, list.Totals.No);
        Assert.Equal(1, list.Totals.Maybe);
        Assert.Equal(5, list.Totals.Guests); // 2 + 3 = 5
    }

    [Fact]
    public async Task Owner_CsvExport_HasBom_AndSemicolon_FormulaInjectionEscaped()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("CSV Test");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        await using (var db = fixture.CreateContext())
        {
            db.Rsvps.AddRange(
                new Rsvp
                {
                    InvitationId = invId,
                    Name = "=cmd|' /C calc'!A0",
                    Attending = RsvpAnswer.Yes,
                    PartySize = 2,
                    Phone = "+998901234567",
                    Note = "@mention note",
                    IpHash = "h",
                    CreatedAt = new DateTimeOffset(2026, 11, 20, 15, 30, 0, TimeSpan.FromHours(5)).ToUniversalTime()
                },
                new Rsvp
                {
                    InvitationId = invId,
                    Name = "-minusName",
                    Attending = RsvpAnswer.No,
                    PartySize = 1,
                    Phone = "+998912345678",
                    Note = "+plusNote",
                    IpHash = "h",
                    CreatedAt = new DateTimeOffset(2026, 11, 20, 16, 0, 0, TimeSpan.FromHours(5)).ToUniversalTime()
                }
            );
            await db.SaveChangesAsync();
        }

        var csvReq = CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps.csv");
        var csvRes = await adminClient.SendAsync(csvReq);
        Assert.Equal(HttpStatusCode.OK, csvRes.StatusCode);
        Assert.Equal("text/csv; charset=utf-8", csvRes.Content.Headers.ContentType?.ToString());

        var bytes = await csvRes.Content.ReadAsByteArrayAsync();

        // 1. Verify UTF-8 BOM: 0xEF, 0xBB, 0xBF
        Assert.True(bytes.Length >= 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes[3..]);

        // 2. Verify separator ;
        var lines = text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        Assert.True(lines.Length >= 3);
        Assert.Equal("name;attending;partySize;parts;phone;note;createdAt", lines[0]);

        // 3. Verify formula injection escaped with single quote
        Assert.Contains("'=cmd|' /C calc'!A0", text);
        Assert.Contains(";+998901234567;", text); // Valid phone numbers are preserved unescaped per OWASP/T-024
        Assert.DoesNotContain("'+998901234567", text);
        Assert.Contains("'@mention note", text);
        Assert.Contains("'-minusName", text);
        Assert.Contains("'+plusNote", text);
    }

    [Fact]
    public async Task Owner_CsvExport_TabAndCarriageReturn_FormulaInjectionEscaped()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("CSV Tab CR Injection Test");
        var (invId, _) = await CreateAndPublishInvitationAsync(adminClient, doc);

        await using (var db = fixture.CreateContext())
        {
            db.Rsvps.Add(new Rsvp
            {
                InvitationId = invId,
                Name = "\t@calc",
                Attending = RsvpAnswer.Yes,
                PartySize = 1,
                Note = "\r=cmd",
                IpHash = "h"
            });
            await db.SaveChangesAsync();
        }

        var csvReq = CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps.csv");
        var csvRes = await adminClient.SendAsync(csvReq);
        Assert.Equal(HttpStatusCode.OK, csvRes.StatusCode);

        var bytes = await csvRes.Content.ReadAsByteArrayAsync();
        var text = Encoding.UTF8.GetString(bytes[3..]); // skip BOM

        // Cells starting with \t and \r must have single-quote prefix and be CSV-quoted
        Assert.Contains("\"\t@calc\"", text.Replace("'\t", "\t")); // verify quote contains '\t
        Assert.Contains("'\t@calc", text);
        Assert.Contains("'\r=cmd", text);
    }

    [Fact]
    public async Task Owner_CsvExport_PhoneNumber_UnescapedOnlyWhenMatchesE164Digits()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("CSV Phone Unescaped Test");
        var (invId, _) = await CreateAndPublishInvitationAsync(adminClient, doc);

        await using (var db = fixture.CreateContext())
        {
            db.Rsvps.AddRange(
                new Rsvp
                {
                    InvitationId = invId,
                    Name = "+notaphone", // invalid phone format -> must be escaped
                    Attending = RsvpAnswer.Yes,
                    PartySize = 1,
                    Phone = "+998901234567", // valid E.164-like (7 to 15 digits) -> unescaped
                    Note = "+123456789012345", // 15 digits -> valid -> unescaped
                    IpHash = "h"
                },
                new Rsvp
                {
                    InvitationId = invId,
                    Name = "Valid User",
                    Attending = RsvpAnswer.No,
                    PartySize = 1,
                    Phone = "+111111", // 6 digits -> too short for ^\+\d{7,15}$ -> escaped
                    Note = "+9999999999999999", // 16 digits -> too long -> escaped
                    IpHash = "h"
                }
            );
            await db.SaveChangesAsync();
        }

        var csvReq = CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps.csv");
        var csvRes = await adminClient.SendAsync(csvReq);
        Assert.Equal(HttpStatusCode.OK, csvRes.StatusCode);

        var bytes = await csvRes.Content.ReadAsByteArrayAsync();
        var text = Encoding.UTF8.GetString(bytes[3..]); // skip BOM

        // Valid phone formats: unescaped
        Assert.Contains(";+998901234567;", text);
        Assert.Contains(";+123456789012345;", text);
        Assert.DoesNotContain("'+998901234567", text);
        Assert.DoesNotContain("'+123456789012345", text);

        // Invalid phone formats: escaped with leading single quote
        Assert.Contains("'+notaphone", text);
        Assert.Contains("'+111111", text);
        Assert.Contains("'+9999999999999999", text);
    }

    [Fact]
    public async Task Owner_IDOR_Defense_Returns404_ForAllEndpoints()
    {
        using var factory = CreateFactory();

        // User A creates invitation
        var clientA = await CreateUserClientAsync(factory, "userA@test.com", "PasswordA123");
        var doc = GetValidDocWithRsvpAndWishes("User A Invitation");
        var (invId, slug) = await CreateAndPublishInvitationAsync(clientA, doc);

        // Add RSVP and Wish for User A
        Guid rsvpId;
        Guid wishId;
        await using (var db = fixture.CreateContext())
        {
            var rsvp = new Rsvp { InvitationId = invId, Name = "A Guest", Attending = RsvpAnswer.Yes, PartySize = 1, IpHash = "h" };
            var wish = new Wish { InvitationId = invId, Name = "A Friend", Message = "Congrats", Status = WishStatus.Approved, IpHash = "h" };
            db.Rsvps.Add(rsvp);
            db.Wishes.Add(wish);
            await db.SaveChangesAsync();
            rsvpId = rsvp.Id;
            wishId = wish.Id;
        }

        // User B tries to access User A's invitation endpoints
        var clientB = await CreateUserClientAsync(factory, "userB@test.com", "PasswordB123");

        // 1. GET rsvps -> 404
        var res1 = await clientB.SendAsync(CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps"));
        Assert.Equal(HttpStatusCode.NotFound, res1.StatusCode);

        // 2. GET rsvps.csv -> 404
        var res2 = await clientB.SendAsync(CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/rsvps.csv"));
        Assert.Equal(HttpStatusCode.NotFound, res2.StatusCode);

        // 3. DELETE rsvp -> 404
        var res3 = await clientB.SendAsync(CreateRequest(HttpMethod.Delete, $"/api/invitations/{invId}/rsvps/{rsvpId}"));
        Assert.Equal(HttpStatusCode.NotFound, res3.StatusCode);

        // 4. GET wishes -> 404
        var res4 = await clientB.SendAsync(CreateRequest(HttpMethod.Get, $"/api/invitations/{invId}/wishes"));
        Assert.Equal(HttpStatusCode.NotFound, res4.StatusCode);

        // 5. PATCH wish -> 404
        var res5 = await clientB.SendAsync(CreateRequest(HttpMethod.Patch, $"/api/invitations/{invId}/wishes/{wishId}", new UpdateWishStatusRequest("Hidden")));
        Assert.Equal(HttpStatusCode.NotFound, res5.StatusCode);

        // 6. DELETE wish -> 404
        var res6 = await clientB.SendAsync(CreateRequest(HttpMethod.Delete, $"/api/invitations/{invId}/wishes/{wishId}"));
        Assert.Equal(HttpStatusCode.NotFound, res6.StatusCode);
    }

    [Fact]
    public async Task Owner_DeleteRsvp_HardDeletes_AndAuditLogged()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Delete RSVP Test");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        Guid rsvpId;
        await using (var db = fixture.CreateContext())
        {
            var r = new Rsvp { InvitationId = invId, Name = "To be deleted", Attending = RsvpAnswer.No, PartySize = 1, IpHash = "h" };
            db.Rsvps.Add(r);
            await db.SaveChangesAsync();
            rsvpId = r.Id;
        }

        var delReq = CreateRequest(HttpMethod.Delete, $"/api/invitations/{invId}/rsvps/{rsvpId}");
        var delRes = await adminClient.SendAsync(delReq);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        await using (var db = fixture.CreateContext())
        {
            var exists = await db.Rsvps.AnyAsync(r => r.Id == rsvpId);
            Assert.False(exists);

            var audit = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == "rsvp.delete" && a.ResourceId == rsvpId.ToString());
            Assert.NotNull(audit);
            Assert.Equal("success", audit.Outcome);
        }
    }

    [Fact]
    public async Task Owner_DeleteWish_SoftDeletes_AndAuditLogged()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var doc = GetValidDocWithRsvpAndWishes("Delete Wish Test");
        var (invId, slug) = await CreateAndPublishInvitationAsync(adminClient, doc);

        Guid wishId;
        await using (var db = fixture.CreateContext())
        {
            var w = new Wish { InvitationId = invId, Name = "To be deleted", Message = "Msg", Status = WishStatus.Approved, IpHash = "h" };
            db.Wishes.Add(w);
            await db.SaveChangesAsync();
            wishId = w.Id;
        }

        var delReq = CreateRequest(HttpMethod.Delete, $"/api/invitations/{invId}/wishes/{wishId}");
        var delRes = await adminClient.SendAsync(delReq);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        await using (var db = fixture.CreateContext())
        {
            // Soft delete: hidden by query filter
            var normalQuery = await db.Wishes.AnyAsync(w => w.Id == wishId);
            Assert.False(normalQuery);

            // But exists with IgnoreQueryFilters
            var softDeleted = await db.Wishes.IgnoreQueryFilters().FirstOrDefaultAsync(w => w.Id == wishId);
            Assert.NotNull(softDeleted);
            Assert.NotNull(softDeleted.DeletedAt);

            var audit = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == "wish.delete" && a.ResourceId == wishId.ToString());
            Assert.NotNull(audit);
            Assert.Equal("success", audit.Outcome);
        }
    }
}
