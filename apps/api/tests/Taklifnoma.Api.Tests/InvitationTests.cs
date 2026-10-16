using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Api.Middleware;
using Taklifnoma.Api.Models;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Api.Tests;

[Trait("Category", "Db")]
public class InvitationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private const string AdminEmail = "admin@taklifnoma.uz";
    private const string AdminPassword = "AdminPassword123";

    private WebApplicationFactory<Program> CreateFactory(Action<IWebHostBuilder>? configure = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", fixture.ConnectionString);
            builder.UseSetting("Seed:AdminEmail", AdminEmail);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
            builder.UseSetting("Auth:AllowSignup", "true");
            builder.UseSetting("Public:BaseUrl", "http://localhost:3000");
            configure?.Invoke(builder);
        });
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        object? body = null,
        string? csrf = "1",
        string? ifMatch = null,
        string? ifNoneMatch = null)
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

        if (ifMatch != null)
        {
            request.Headers.Add("If-Match", ifMatch);
        }

        if (ifNoneMatch != null)
        {
            request.Headers.Add("If-None-Match", ifNoneMatch);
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

    private static JsonNode GetValidDocNode(string title = "Olim va Fotima nikoh to'yi")
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-minimal.json");
        var jsonText = File.ReadAllText(filePath);
        var doc = JsonNode.Parse(jsonText)!;
        doc["event"]!["title"]!["uz-Latn"] = title;
        doc["theme"]!["preset"] = "anor";
        doc["theme"]!["fonts"]!["display"] = "cormorant-garamond";
        doc["theme"]!["fonts"]!["body"] = "inter";
        return doc;
    }

    [Fact]
    public async Task Create_ValidDocument_Returns201_AndDetailDto()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("My Title", null, GetValidDocNode()));
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var detail = await res.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        Assert.Equal(1, detail.DraftRevision);
        Assert.Equal(InvitationStatus.Draft, detail.Status);
        Assert.Equal(SlugKind.Random, detail.SlugKind);
        Assert.Equal(8, detail.Slug.Length);
        Assert.Equal($"http://localhost:3000/{detail.Slug}", detail.PublicUrl);
    }

    [Fact]
    public async Task Create_InvalidDocument_Returns422_WithIssues()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var invalidDoc = GetValidDocNode();
        invalidDoc["defaultLocale"] = "en"; // not in locales list

        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Invalid", null, invalidDoc));
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        Assert.True(body.ContainsKey("issues"));
    }

    [Fact]
    public async Task Create_VanitySlug_AsUser_Returns403()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", "my-custom-slug", GetValidDocNode()));
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Create_VanitySlug_AsAdmin_Returns201()
    {
        using var factory = CreateFactory();
        var client = await CreateAdminClientAsync(factory);

        var vanity = $"admin-slug-{Guid.NewGuid():N}"[..20];
        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Admin Title", vanity, GetValidDocNode()));
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var detail = await res.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        Assert.Equal(vanity, detail.Slug);
        Assert.Equal(SlugKind.Vanity, detail.SlugKind);
    }

    [Fact]
    public async Task Create_ReservedSlug_Returns422()
    {
        using var factory = CreateFactory();
        var client = await CreateAdminClientAsync(factory);

        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", "admin", GetValidDocNode()));
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
    }

    [Fact]
    public async Task Draft_CorrectIfMatch_IncrementsRevision_AndReturnsETag()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        var updatedDoc = GetValidDocNode("Yangilangan Sarlavha");
        var updateReq = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(updatedDoc), ifMatch: "\"1\"");
        using var updateRes = await client.SendAsync(updateReq, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        Assert.True(updateRes.Headers.Contains("ETag"));
        Assert.Equal("\"2\"", updateRes.Headers.ETag?.Tag);

        var updateBody = await updateRes.Content.ReadFromJsonAsync<UpdateDraftResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(updateBody);
        Assert.Equal(2, updateBody.DraftRevision);
    }

    [Fact]
    public async Task Draft_StaleIfMatch_Returns409_WithServerCopy()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        // Advance revision to 2
        var update1 = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Ver 2")), ifMatch: "\"1\"");
        using var res1 = await client.SendAsync(update1, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);

        // Stale update with If-Match: "1"
        var staleReq = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Ver 3")), ifMatch: "\"1\"");
        using var staleRes = await client.SendAsync(staleReq, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, staleRes.StatusCode);
        var conflict = await staleRes.Content.ReadFromJsonAsync<DraftConflictResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(conflict);
        Assert.Equal(2, conflict.DraftRevision);
    }

    [Fact]
    public async Task Draft_MissingIfMatch_Returns428()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        var updateReq = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode()), ifMatch: null);
        using var updateRes = await client.SendAsync(updateReq, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.PreconditionRequired, updateRes.StatusCode);
    }

    [Fact]
    public async Task Draft_TwoParallelPuts_ExactlyOneSucceeds()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        var put1 = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Race 1")), ifMatch: "\"1\"");
        var put2 = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Race 2")), ifMatch: "\"1\"");

        var responses = await Task.WhenAll(
            client.SendAsync(put1, TestContext.Current.CancellationToken),
            client.SendAsync(put2, TestContext.Current.CancellationToken));

        var statusCodes = responses.Select(r => r.StatusCode).ToList();
        Assert.Contains(HttpStatusCode.OK, statusCodes);
        Assert.Contains(HttpStatusCode.Conflict, statusCodes);
    }

    [Fact]
    public async Task Draft_AutosaveVersions_CappedAt20()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Title", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        await using (var db = fixture.CreateContext())
        {
            var user = await db.Users.FirstAsync(TestContext.Current.CancellationToken);
            var baseTime = DateTimeOffset.UtcNow.AddHours(-10);
            for (var i = 0; i < 25; i++)
            {
                db.InvitationVersions.Add(new InvitationVersion
                {
                    Id = Guid.CreateVersion7(),
                    InvitationId = created.Id,
                    Doc = "{}",
                    SchemaVersion = 1,
                    Kind = VersionKind.Autosave,
                    CreatedBy = user.Id,
                    CreatedAt = baseTime.AddMinutes(i * 10)
                });
            }
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Trigger a draft update with If-Match: "1"
        var updateReq = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Autosave prune")), ifMatch: "\"1\"");
        using var updateRes = await client.SendAsync(updateReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        await using (var db = fixture.CreateContext())
        {
            var autosaves = await db.InvitationVersions
                .Where(v => v.InvitationId == created.Id && v.Kind == VersionKind.Autosave)
                .CountAsync(TestContext.Current.CancellationToken);

            Assert.True(autosaves <= 20, $"Expected at most 20 autosaves, got {autosaves}");
        }
    }

    [Fact]
    public async Task IDOR_UserB_Gets404_OnAllEndpoints_ForUserA_Invitation()
    {
        using var factory = CreateFactory();
        var userA = await CreateUserClientAsync(factory, $"user_a_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var userB = await CreateUserClientAsync(factory, $"user_b_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var admin = await CreateAdminClientAsync(factory);

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("User A Title", null, GetValidDocNode()));
        using var createRes = await userA.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        var id = created.Id;

        // User B gets 404 everywhere
        using var getRes = await userB.SendAsync(CreateRequest(HttpMethod.Get, $"/api/invitations/{id}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);

        using var putRes = await userB.SendAsync(CreateRequest(HttpMethod.Put, $"/api/invitations/{id}/draft", new UpdateDraftRequest(GetValidDocNode()), ifMatch: "\"1\""), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, putRes.StatusCode);

        using var patchRes = await userB.SendAsync(CreateRequest(HttpMethod.Patch, $"/api/invitations/{id}", new ChangeSlugRequest("slug-b")), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, patchRes.StatusCode);

        using var pubRes = await userB.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{id}/publish", new PublishRequest(1)), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, pubRes.StatusCode);

        using var unpubRes = await userB.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{id}/unpublish"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, unpubRes.StatusCode);

        using var delRes = await userB.SendAsync(CreateRequest(HttpMethod.Delete, $"/api/invitations/{id}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, delRes.StatusCode);

        // Admin can access User A's invitation
        using var adminGet = await admin.SendAsync(CreateRequest(HttpMethod.Get, $"/api/invitations/{id}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, adminGet.StatusCode);

        // Admin can list all invitations
        using var adminListAll = await admin.SendAsync(CreateRequest(HttpMethod.Get, "/api/invitations?all=true"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, adminListAll.StatusCode);
        var allList = await adminListAll.Content.ReadFromJsonAsync<List<InvitationSummaryDto>>(TestContext.Current.CancellationToken);
        Assert.NotNull(allList);
        Assert.Contains(allList, i => i.Id == id);
    }

    [Fact]
    public async Task Publish_CreatesImmutableVersion_DraftEditsDoNotAffectPublic()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var publicClient = factory.CreateClient();

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Initial", null, GetValidDocNode("Initial Published Title")));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        // Public is 404 before publish
        using var beforePub = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, beforePub.StatusCode);

        // Publish
        var pubReq = CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(1));
        using var pubRes = await client.SendAsync(pubReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);
        var pubBody = await pubRes.Content.ReadFromJsonAsync<PublishResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(pubBody);

        // Public is now 200
        using var afterPub = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, afterPub.StatusCode);
        var pubDoc = await afterPub.Content.ReadFromJsonAsync<PublicInvitationResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(pubDoc);
        Assert.Equal("Initial Published Title", pubDoc.Doc["event"]?["title"]?["uz-Latn"]?.ToString());

        // Modify draft to rev 2
        var updateReq = CreateRequest(HttpMethod.Put, $"/api/invitations/{created.Id}/draft", new UpdateDraftRequest(GetValidDocNode("Modified Draft Title")), ifMatch: "\"1\"");
        using var updateRes = await client.SendAsync(updateReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        // Public snapshot is UNCHANGED
        using var pubCheck = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubCheck.StatusCode);
        var stillOldDoc = await pubCheck.Content.ReadFromJsonAsync<PublicInvitationResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(stillOldDoc);
        Assert.Equal("Initial Published Title", stillOldDoc.Doc["event"]?["title"]?["uz-Latn"]?.ToString());

        // Publish again with expectedRevision = 2
        var pubReq2 = CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(2));
        using var pubRes2 = await client.SendAsync(pubReq2, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes2.StatusCode);
        var pubBody2 = await pubRes2.Content.ReadFromJsonAsync<PublishResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(pubBody2);
        Assert.NotEqual(pubBody.VersionId, pubBody2.VersionId);

        // Now public snapshot reflects the second publication
        using var pubCheck2 = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubCheck2.StatusCode);
        var newPubDoc = await pubCheck2.Content.ReadFromJsonAsync<PublicInvitationResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(newPubDoc);
        Assert.Equal("Modified Draft Title", newPubDoc.Doc["event"]?["title"]?["uz-Latn"]?.ToString());
    }

    [Fact]
    public async Task Public_GroupFilter_And_UnknownToken()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var publicClient = factory.CreateClient();

        // Create doc with two parts
        var doc = GetValidDocNode();
        var parts = (JsonArray)doc["event"]!["parts"]!;
        parts.Add(new JsonObject
        {
            ["id"] = "bazm",
            ["kind"] = "kelin_salom",
            ["label"] = new JsonObject { ["uz-Latn"] = "Kelin salom" },
            ["start"] = "2026-10-26T10:00:00+05:00",
            ["venue"] = new JsonObject
            {
                ["name"] = new JsonObject { ["uz-Latn"] = "To'yxona" },
                ["address"] = new JsonObject { ["uz-Latn"] = "Toshkent" }
            }
        });

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Group Test", null, doc));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        // Create two groups directly in DB
        await using (var db = fixture.CreateContext())
        {
            db.InvitationGroups.AddRange(
                new InvitationGroup
                {
                    Id = Guid.CreateVersion7(),
                    InvitationId = created.Id,
                    Token = "tuyonly1",
                    Name = "To'y Mehmondorligi",
                    PartIds = ["tuy"],
                    Greeting = """{"uz-Latn":"Hurmatli mehmon"}""",
                    MaxParty = 2,
                    IsDefault = false,
                },
                new InvitationGroup
                {
                    Id = Guid.CreateVersion7(),
                    InvitationId = created.Id,
                    Token = "default8",
                    Name = "Barcha Qatnashuvchilar",
                    PartIds = ["tuy", "bazm"],
                    Greeting = """{"uz-Latn":"Aziz qadrdonlar"}""",
                    MaxParty = 4,
                    IsDefault = true,
                });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Publish
        using var pubRes = await client.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(1)), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        // 1. Query with ?g=tuyonly1 -> only part "tuy" visible, greeting is "Hurmatli mehmon", maxParty 2. Group name NOT present!
        using var g1Res = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}?g=tuyonly1", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, g1Res.StatusCode);
        var g1 = await g1Res.Content.ReadFromJsonAsync<PublicInvitationResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(g1);
        var g1Parts = (JsonArray)g1.Doc["event"]!["parts"]!;
        Assert.Single(g1Parts);
        Assert.Equal("tuy", g1Parts[0]!["id"]?.ToString());
        Assert.Equal("Hurmatli mehmon", g1.Audience.Greeting?["uz-Latn"]?.ToString());
        Assert.Equal(2, g1.Audience.MaxParty);

        // 2. Query with unknown token ?g=unknown -> falls back to default group ("default8")
        using var unknownRes = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}?g=unknown", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, unknownRes.StatusCode);
        var defGroup = await unknownRes.Content.ReadFromJsonAsync<PublicInvitationResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(defGroup);
        var defParts = (JsonArray)defGroup.Doc["event"]!["parts"]!;
        Assert.Equal(2, defParts.Count);
        Assert.Equal("Aziz qadrdonlar", defGroup.Audience.Greeting?["uz-Latn"]?.ToString());
        Assert.Equal(4, defGroup.Audience.MaxParty);
    }

    [Fact]
    public async Task Public_Caching_ETag_304()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var publicClient = factory.CreateClient();

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Caching", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        using var pubRes = await client.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(1)), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        // First public GET -> 200 with ETag & Cache-Control
        using var firstGet = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, firstGet.StatusCode);
        Assert.True(firstGet.Headers.Contains("ETag"));
        Assert.True(firstGet.Headers.Contains("Cache-Control"));
        Assert.Contains("public, max-age=60, stale-while-revalidate=600", firstGet.Headers.CacheControl?.ToString());

        var etag = firstGet.Headers.ETag?.ToString();
        Assert.NotNull(etag);

        // Second GET with If-None-Match -> 304 Not Modified
        var ifNoneReq = CreateRequest(HttpMethod.Get, $"/api/public/invitations/{created.Slug}", ifNoneMatch: etag);
        using var secondGet = await publicClient.SendAsync(ifNoneReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotModified, secondGet.StatusCode);
    }

    [Fact]
    public async Task Public_Expired_Returns410()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var publicClient = factory.CreateClient();

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Expiring", null, GetValidDocNode()));
        using var createRes = await client.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        using var pubRes = await client.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(1)), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        // Expire the invitation in DB
        await using (var db = fixture.CreateContext())
        {
            var inv = await db.Invitations.FindAsync([created.Id], TestContext.Current.CancellationToken);
            inv!.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var expiredGet = await publicClient.GetAsync($"/api/public/invitations/{created.Slug}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Gone, expiredGet.StatusCode);
    }

    [Fact]
    public async Task Public_SlugChange_Returns301Redirect()
    {
        using var factory = CreateFactory();
        var admin = await CreateAdminClientAsync(factory);
        var publicClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var initialVanity = $"old-{Guid.NewGuid():N}"[..20];
        var newVanity = $"new-{Guid.NewGuid():N}"[..20];

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Slug Change", initialVanity, GetValidDocNode()));
        using var createRes = await admin.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        // Publish
        using var pubRes = await admin.SendAsync(CreateRequest(HttpMethod.Post, $"/api/invitations/{created.Id}/publish", new PublishRequest(1)), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        // Change slug
        var patchReq = CreateRequest(HttpMethod.Patch, $"/api/invitations/{created.Id}", new ChangeSlugRequest(newVanity));
        using var patchRes = await admin.SendAsync(patchReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // GET on old slug -> 301 Moved Permanently to /api/public/invitations/{newVanity}
        using var oldGet = await publicClient.GetAsync($"/api/public/invitations/{initialVanity}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.MovedPermanently, oldGet.StatusCode);
        Assert.Equal($"/api/public/invitations/{newVanity}", oldGet.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Deletion_ReservesSlugFor90Days()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");
        var admin = await CreateAdminClientAsync(factory);

        var vanity = $"del-{Guid.NewGuid():N}"[..20];
        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("To Delete", vanity, GetValidDocNode()));
        using var createRes = await admin.SendAsync(createReq, TestContext.Current.CancellationToken);
        var created = await createRes.Content.ReadFromJsonAsync<InvitationDetailDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);

        // Delete the invitation
        using var delRes = await admin.SendAsync(CreateRequest(HttpMethod.Delete, $"/api/invitations/{created.Id}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        // Attempting to claim the deleted slug with another invitation -> 422 (quarantined)
        var claimReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Claim", vanity, GetValidDocNode()));
        using var claimRes = await admin.SendAsync(claimReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, claimRes.StatusCode);
    }

    [Fact]
    public async Task Csrf_HeaderRequired_SmokeTest()
    {
        using var factory = CreateFactory();
        var client = await CreateUserClientAsync(factory, $"u_{Guid.NewGuid():N}@test.uz", "UserPass123!");

        // Request with missing CSRF header (csrf = null)
        var req = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("No CSRF", null, GetValidDocNode()), csrf: null);
        using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
