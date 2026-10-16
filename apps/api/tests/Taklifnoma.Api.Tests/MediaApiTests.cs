#pragma warning disable xUnit1051

using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Taklifnoma.Api.Middleware;
using Taklifnoma.Api.Models;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Media;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Services;
using Xunit;

namespace Taklifnoma.Api.Tests;

[Trait("Category", "Db")]
public class MediaApiTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IDisposable
{
    private const string AdminEmail = "admin@taklifnoma.uz";
    private const string AdminPassword = "AdminPassword123";

    private readonly string _testMediaRoot = Path.Combine(Path.GetTempPath(), "taklifnoma_api_media_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_testMediaRoot))
        {
            try
            {
                Directory.Delete(_testMediaRoot, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    private WebApplicationFactory<Program> CreateFactory()
    {
        Directory.CreateDirectory(_testMediaRoot);
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", fixture.ConnectionString);
            builder.UseSetting("Seed:AdminEmail", AdminEmail);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
            builder.UseSetting("Auth:AllowSignup", "true");
            builder.UseSetting("Public:BaseUrl", "http://localhost:3000");
            builder.UseSetting("Media:Root", Path.Combine(_testMediaRoot, "media"));
            builder.UseSetting("Media:Quarantine", Path.Combine(_testMediaRoot, "quarantine"));
            builder.UseSetting("Media:PublicBaseUrl", "/media");
        });
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null, string? csrf = "1")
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

    private static async Task<(HttpClient Client, Guid UserId)> CreateRegularUserClientAsync(WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var signupReq = CreateRequest(HttpMethod.Post, "/api/auth/signup", new SignupRequest(email, password, "User " + email, "uz"));
        var signupRes = await client.SendAsync(signupReq);
        Assert.Equal(HttpStatusCode.OK, signupRes.StatusCode);

        var signupContent = await signupRes.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(signupContent);
        var userId = Guid.Parse(signupContent["id"]!.ToString());

        return (client, userId);
    }

    private static byte[] GenerateAudioFixture(double durationSeconds = 2.0)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.mp3");
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = FfmpegLocator.FfmpegPath,
                Arguments = $"-nostdin -hide_banner -f lavfi -i sine=frequency=440:duration={durationSeconds.ToString(CultureInfo.InvariantCulture)} -c:a libmp3lame -b:a 128k -y \"{tempFile}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process == null)
            {
                throw new InvalidOperationException("Failed to start ffmpeg");
            }

            process.WaitForExit(15000);
            if (process.ExitCode != 0 || !File.Exists(tempFile))
            {
                throw new InvalidOperationException($"ffmpeg failed with exit code {process.ExitCode}");
            }

            return File.ReadAllBytes(tempFile);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { }
            }
        }
    }

    [Fact]
    public async Task Upload_MissingRightsConfirmed_Returns422()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent([1, 2, 3]), "file", "test.mp3");
        // rightsConfirmed omitted / false

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio")
        {
            Content = form
        };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await adminClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(json);
        Assert.Equal("MEDIA_RIGHTS_REQUIRED", json["code"]?.ToString());
    }

    [Fact]
    public async Task Upload_Exceeds10MiB_Returns413()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        // 10.5 MiB payload
        var largeBuffer = new byte[10 * 1024 * 1024 + 500 * 1024];

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(largeBuffer), "file", "oversized.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio")
        {
            Content = form
        };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await adminClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Upload_RenamedTxtToMp3_Returns415()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var fakeContent = Encoding.UTF8.GetBytes("This is plain text pretending to be MP3 audio.");

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(fakeContent), "file", "song.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio")
        {
            Content = form
        };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await adminClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(json);
        Assert.Equal("MEDIA_UNSUPPORTED", json["code"]?.ToString());
    }

    [FfmpegFact]
    public async Task Upload_HappyPath_TranscodesAndServesWithRange()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var audioBytes = GenerateAudioFixture(durationSeconds: 2.0);

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(audioBytes), "file", "test_song.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio")
        {
            Content = form
        };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await adminClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(content);
        var assetId = Guid.Parse(content["id"]!.ToString());
        Assert.NotEqual(Guid.Empty, assetId);
        var durationMs = content["durationMs"]!.GetValue<int>();
        Assert.True(durationMs > 1000 && durationMs < 3000);
        var bytes = content["bytes"]!.GetValue<long>();
        Assert.True(bytes > 0);
        var url = content["url"]!.ToString();
        Assert.StartsWith("/media/audio/", url);

        // 1. GET full file
        var anonymousClient = factory.CreateClient();
        var getRes = await anonymousClient.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        Assert.Equal("audio/mpeg", getRes.Content.Headers.ContentType?.MediaType);
        Assert.Equal("public, max-age=31536000, immutable", getRes.Headers.CacheControl?.ToString());
        Assert.Equal("nosniff", getRes.Headers.GetValues("X-Content-Type-Options").FirstOrDefault());

        // 2. GET Range request (bytes=0-100)
        var rangeReq = new HttpRequestMessage(HttpMethod.Get, url);
        rangeReq.Headers.Range = new RangeHeaderValue(0, 100);
        var rangeRes = await anonymousClient.SendAsync(rangeReq);
        Assert.Equal(HttpStatusCode.PartialContent, rangeRes.StatusCode);
        Assert.Equal(101, rangeRes.Content.Headers.ContentLength);
        Assert.Equal("bytes", rangeRes.Headers.AcceptRanges.FirstOrDefault());
        Assert.NotNull(rangeRes.Content.Headers.ContentRange);

        // 3. GET /api/media?kind=audio shows this asset
        var listReq = CreateRequest(HttpMethod.Get, "/api/media?kind=audio");
        var listRes = await adminClient.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var list = await listRes.Content.ReadFromJsonAsync<List<MediaAssetDto>>();
        Assert.NotNull(list);
        Assert.Contains(list, a => a.Id == assetId && a.OriginalName == "test_song.mp3");
    }

    [FfmpegFact]
    public async Task Upload_Deduplication_ReturnsSameAssetId()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var audioBytes = GenerateAudioFixture(durationSeconds: 1.5);

        // First upload
        using var form1 = new MultipartFormDataContent();
        form1.Add(new ByteArrayContent(audioBytes), "file", "track1.mp3");
        form1.Add(new StringContent("true"), "rightsConfirmed");

        var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio") { Content = form1 };
        req1.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");
        var res1 = await adminClient.SendAsync(req1);
        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);
        var json1 = await res1.Content.ReadFromJsonAsync<JsonObject>();
        var id1 = Guid.Parse(json1!["id"]!.ToString());

        // Second upload (identical audio)
        using var form2 = new MultipartFormDataContent();
        form2.Add(new ByteArrayContent(audioBytes), "file", "track2.mp3");
        form2.Add(new StringContent("true"), "rightsConfirmed");

        var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio") { Content = form2 };
        req2.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");
        var res2 = await adminClient.SendAsync(req2);
        Assert.Equal(HttpStatusCode.Created, res2.StatusCode);
        var json2 = await res2.Content.ReadFromJsonAsync<JsonObject>();
        var id2 = Guid.Parse(json2!["id"]!.ToString());

        Assert.Equal(id1, id2);

        // Verify only 1 non-deleted row in DB for this Sha256
        await using var db = fixture.CreateContext();
        var assets = await db.MediaAssets.Where(m => m.Id == id1).ToListAsync();
        Assert.Single(assets);
    }

    [FfmpegFact]
    public async Task Upload_TooLong_Returns422()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        // 400 seconds (> 360 seconds limit)
        var longAudio = GenerateAudioFixture(durationSeconds: 400.0);

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(longAudio), "file", "long_speech.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio") { Content = form };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await adminClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(json);
        Assert.Equal("MEDIA_TOO_LONG", json["code"]?.ToString());
    }

    [FfmpegFact]
    public async Task Upload_QuotaExceeded_Returns422()
    {
        using var factory = CreateFactory();
        var (client, userId) = await CreateRegularUserClientAsync(factory, "quota_user@test.uz", "StrongPassword123");

        // Seed an existing 50 MiB asset in DB directly for this user
        await using (var db = fixture.CreateContext())
        {
            db.MediaAssets.Add(new MediaAsset
            {
                Id = Guid.CreateVersion7(),
                OwnerId = userId,
                Kind = MediaKind.Audio,
                Mime = "audio/mpeg",
                Bytes = 50 * 1024 * 1024, // 50 MiB quota reached
                Sha256 = new string('e', 64),
                StoragePath = $"audio/{userId}/{new string('e', 64)}.mp3",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // Now upload a 2-second audio (~32 KB), which will push over 50 MiB
        var audioBytes = GenerateAudioFixture(durationSeconds: 2.0);

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(audioBytes), "file", "exceed.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio") { Content = form };
        request.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(json);
        Assert.Equal("MEDIA_QUOTA", json["code"]?.ToString());
    }

    [Fact]
    public async Task Delete_IDOR_Returns404()
    {
        using var factory = CreateFactory();
        var (userA, userAId) = await CreateRegularUserClientAsync(factory, "user_a@test.uz", "StrongPassword123");
        var (userB, _) = await CreateRegularUserClientAsync(factory, "user_b@test.uz", "StrongPassword123");

        // User A has an asset in DB
        var assetId = Guid.CreateVersion7();
        await using (var db = fixture.CreateContext())
        {
            db.MediaAssets.Add(new MediaAsset
            {
                Id = assetId,
                OwnerId = userAId,
                Kind = MediaKind.Audio,
                Mime = "audio/mpeg",
                Bytes = 1000,
                Sha256 = new string('f', 64),
                StoragePath = $"audio/{userAId}/{new string('f', 64)}.mp3",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // User B attempts to delete User A's asset -> 404
        var deleteReq = CreateRequest(HttpMethod.Delete, $"/api/media/{assetId}");
        var deleteRes = await userB.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NotFound, deleteRes.StatusCode);

        // User A deletes their own asset -> 204
        var deleteOwnerReq = CreateRequest(HttpMethod.Delete, $"/api/media/{assetId}");
        var deleteOwnerRes = await userA.SendAsync(deleteOwnerReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteOwnerRes.StatusCode);

        // Verify soft deleted
        await using (var db = fixture.CreateContext())
        {
            var inDb = await db.MediaAssets.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == assetId);
            Assert.NotNull(inDb);
            Assert.NotNull(inDb.DeletedAt);
        }
    }

    [Fact]
    public async Task Publish_MissingAssetId_Returns422()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        var missingAssetId = Guid.NewGuid();

        // Draft document with non-existent uploaded music asset
        var doc = GetValidDocWithUploadedMusic(missingAssetId);

        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest(null, null, doc));
        var createRes = await adminClient.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<JsonObject>();
        var invId = Guid.Parse(created!["id"]!.ToString());

        // Publish -> 422 DOC_ASSET_MISSING
        var pubReq = CreateRequest(HttpMethod.Post, $"/api/invitations/{invId}/publish", new PublishRequest(1));
        var pubRes = await adminClient.SendAsync(pubReq);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, pubRes.StatusCode);

        var json = await pubRes.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(json);
        Assert.Equal("DOC_ASSET_MISSING", json["code"]?.ToString());
    }

    [FfmpegFact]
    public async Task PublicSnapshot_IncludesAssets_AndOmitsWhenDeleted()
    {
        using var factory = CreateFactory();
        var adminClient = await CreateAdminClientAsync(factory);

        // 1. Upload valid audio
        var audioBytes = GenerateAudioFixture(durationSeconds: 2.0);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(audioBytes), "file", "wedding_song.mp3");
        form.Add(new StringContent("true"), "rightsConfirmed");

        var uploadReq = new HttpRequestMessage(HttpMethod.Post, "/api/media/audio") { Content = form };
        uploadReq.Headers.Add(CsrfProtectionMiddleware.HeaderName, "1");
        var uploadRes = await adminClient.SendAsync(uploadReq);
        Assert.Equal(HttpStatusCode.Created, uploadRes.StatusCode);
        var uploadJson = await uploadRes.Content.ReadFromJsonAsync<JsonObject>();
        var assetId = Guid.Parse(uploadJson!["id"]!.ToString());

        // 2. Create invitation referencing this uploaded asset
        var doc = GetValidDocWithUploadedMusic(assetId);
        var createReq = CreateRequest(HttpMethod.Post, "/api/invitations", new CreateInvitationRequest("Music Wedding", null, doc));
        var createRes = await adminClient.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var createdJson = await createRes.Content.ReadFromJsonAsync<JsonObject>();
        var invId = Guid.Parse(createdJson!["id"]!.ToString());
        var slug = createdJson["slug"]!.ToString();

        // 3. Publish succeeds
        var pubReq = CreateRequest(HttpMethod.Post, $"/api/invitations/{invId}/publish", new PublishRequest(1));
        var pubRes = await adminClient.SendAsync(pubReq);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        // 4. Public snapshot includes "assets" object with assetId URL
        var anonClient = factory.CreateClient();
        var snapRes = await anonClient.GetFromJsonAsync<JsonObject>($"/api/public/invitations/{slug}");
        Assert.NotNull(snapRes);
        var assetsObj = snapRes["assets"]?.AsObject();
        Assert.NotNull(assetsObj);
        Assert.True(assetsObj.ContainsKey(assetId.ToString()));
        var assetEntry = assetsObj[assetId.ToString()]?.AsObject();
        Assert.NotNull(assetEntry);
        Assert.Equal("audio/mpeg", assetEntry["mime"]?.ToString());
        Assert.StartsWith("/media/audio/", assetEntry["url"]?.ToString());

        // 5. Delete asset -> public snapshot omits it (plays no music)
        var delReq = CreateRequest(HttpMethod.Delete, $"/api/media/{assetId}");
        var delRes = await adminClient.SendAsync(delReq);
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        var snapRes2 = await anonClient.GetFromJsonAsync<JsonObject>($"/api/public/invitations/{slug}");
        Assert.NotNull(snapRes2);
        var assetsObj2 = snapRes2["assets"]?.AsObject();
        Assert.NotNull(assetsObj2);
        Assert.False(assetsObj2.ContainsKey(assetId.ToString()));
    }

    private static JsonNode GetValidDocWithUploadedMusic(Guid assetId)
    {
        var filePath = Path.Combine(TestPaths.KitRoot, "test", "golden", "v1-minimal.json");
        var jsonText = File.ReadAllText(filePath);
        var doc = JsonNode.Parse(jsonText)!;
        doc["theme"]!["preset"] = "anor";
        doc["theme"]!["fonts"]!["display"] = "cormorant-garamond";
        doc["theme"]!["fonts"]!["body"] = "inter";
        doc["music"] = new JsonObject
        {
            ["source"] = "upload",
            ["assetId"] = assetId.ToString(),
            ["startAt"] = 0,
            ["volume"] = 0.8,
            ["loop"] = true
        };
        return doc;
    }
}
