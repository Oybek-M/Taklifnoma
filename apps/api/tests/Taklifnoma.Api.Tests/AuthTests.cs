using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taklifnoma.Api.Middleware;
using Taklifnoma.Api.Models;
using Taklifnoma.Domain;
using Taklifnoma.Domain.Entities;
using Taklifnoma.Infrastructure.Identity;
using Taklifnoma.Infrastructure.Services;

namespace Taklifnoma.Api.Tests;

[Trait("Category", "Db")]
public class AuthTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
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
            configure?.Invoke(builder);
        });
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null, string? csrf = "1", string? origin = null, string? ip = null)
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

        if (origin != null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (ip != null)
        {
            request.Headers.Add("X-Forwarded-For", ip);
        }

        return request;
    }

    [Fact]
    public async Task Seed_CreatesAdminExactlyOnce_SecondStartupCreatesNoDuplicate()
    {
        using var factory1 = CreateFactory();
        using var client1 = factory1.CreateClient();

        // Trigger startup
        var ready = await client1.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);

        await using var context = fixture.CreateContext();
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == AdminEmail, TestContext.Current.CancellationToken);
        Assert.NotNull(admin);
        Assert.Equal("Super Admin", admin.DisplayName);
        Assert.True(admin.EmailConfirmed);

        // Check roles
        var roles = await context.Roles.Select(r => r.Name).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Contains(AppRoles.SuperAdmin, roles);
        Assert.Contains(AppRoles.Admin, roles);
        Assert.Contains(AppRoles.User, roles);

        var adminUsersBefore = await context.Users.Where(u => u.Email == AdminEmail).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Single(adminUsersBefore);

        // Second startup with the same database
        using var factory2 = CreateFactory();
        using var client2 = factory2.CreateClient();
        await client2.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        var adminUsersAfter = await context.Users.Where(u => u.Email == AdminEmail).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Single(adminUsersAfter);
    }

    [Fact]
    public async Task Login_CorrectCredentials_Returns200_And_CookieWithExpectedAttributes()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var request = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword, Remember: true));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await response.Content.ReadFromJsonAsync<MeDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(me);
        Assert.Equal(AdminEmail, me.Email);
        Assert.Equal("Super Admin", me.DisplayName);
        Assert.Contains(AppRoles.SuperAdmin, me.Roles);

        // Verify cookie attributes in Development
        Assert.True(response.Headers.Contains("Set-Cookie"));
        var setCookie = response.Headers.GetValues("Set-Cookie").FirstOrDefault(c => c.StartsWith("tk_auth=", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(setCookie);

        var cookieLower = setCookie.ToLowerInvariant();
        Assert.Contains("httponly", cookieLower);
        Assert.Contains("samesite=lax", cookieLower);
        Assert.Contains("path=/", cookieLower);
        Assert.DoesNotContain("domain=", cookieLower);
    }

    [Fact]
    public async Task Login_ProductionEnvironment_UsesHostPrefixAndAlwaysSecure()
    {
        using var factory = CreateFactory(b => b.UseEnvironment("Production"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var request = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.True(response.Headers.Contains("Set-Cookie"));
        var setCookie = response.Headers.GetValues("Set-Cookie").FirstOrDefault(c => c.StartsWith("__Host-tk=", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(setCookie);

        var cookieLower = setCookie.ToLowerInvariant();
        Assert.Contains("secure", cookieLower);
        Assert.Contains("httponly", cookieLower);
        Assert.Contains("samesite=lax", cookieLower);
        Assert.Contains("path=/", cookieLower);
        Assert.DoesNotContain("domain=", cookieLower);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401_WithSameBodyAsUnknownEmail()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var reqWrongPass = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, "WrongPassword999"));
        using var resWrongPass = await client.SendAsync(reqWrongPass, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, resWrongPass.StatusCode);
        var bodyWrongPass = await resWrongPass.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var reqUnknown = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest("unknown_user@example.com", "WrongPassword999"));
        using var resUnknown = await client.SendAsync(reqUnknown, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, resUnknown.StatusCode);
        var bodyUnknown = await resUnknown.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Must return the exact same body/message for unknown email and wrong password
        Assert.Equal(bodyWrongPass, bodyUnknown);
        Assert.Contains("Invalid email or password", bodyWrongPass);
    }

    [Fact]
    public async Task Login_After5WrongAttempts_Returns423_Locked()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        // Create a dedicated user for lockout testing
        const string lockoutEmail = "lockout_test@taklifnoma.uz";
        const string correctPassword = "UserPassword123";
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = lockoutEmail,
                Email = lockoutEmail,
                EmailConfirmed = true,
                Status = UserStatus.Active
            };
            var createResult = await userManager.CreateAsync(user, correctPassword);
            Assert.True(createResult.Succeeded);
        }

        // 4 failed attempts -> 401
        for (int i = 1; i <= 4; i++)
        {
            var req = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(lockoutEmail, "BadPassword123"), ip: $"192.0.2.{i}");
            using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }

        // 5th failed attempt -> 423 Locked with Retry-After header
        var req5 = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(lockoutEmail, "BadPassword123"), ip: "192.0.2.5");
        using var res5 = await client.SendAsync(req5, TestContext.Current.CancellationToken);
        Assert.Equal((HttpStatusCode)423, res5.StatusCode);
        Assert.True(res5.Headers.Contains("Retry-After"));

        // 6th attempt (even with correct password) -> 423 Locked
        var req6 = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(lockoutEmail, correctPassword), ip: "192.0.2.6");
        using var res6 = await client.SendAsync(req6, TestContext.Current.CancellationToken);
        Assert.Equal((HttpStatusCode)423, res6.StatusCode);
        Assert.True(res6.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task RateLimit_Login_6thRequestInMinute_Returns429()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        const string clientIp = "198.51.100.99";

        // First 5 requests from this IP pass through rate limiter
        for (int i = 1; i <= 5; i++)
        {
            var req = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest("user@example.com", "any-password-1"), ip: clientIp);
            using var res = await client.SendAsync(req, TestContext.Current.CancellationToken);
            Assert.NotEqual((HttpStatusCode)429, res.StatusCode);
        }

        // 6th request from the same IP must be rate limited with 429
        var req6 = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest("user@example.com", "any-password-1"), ip: clientIp);
        using var res6 = await client.SendAsync(req6, TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode)429, res6.StatusCode);
        Assert.True(res6.Headers.Contains("Retry-After"));
        Assert.Equal("application/problem+json", res6.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Me_WithoutCookie_Returns401_Json_NotRedirect()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
    }

    [Fact]
    public async Task Logout_WithoutCsrfHeader_Returns403_WithCsrfHeader_Returns204()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // 1. Log in to establish cookie
        var loginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword));
        using var loginRes = await client.SendAsync(loginReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // 2. Logout without CSRF header -> 403 Forbidden
        var logoutWithoutCsrf = CreateRequest(HttpMethod.Post, "/api/auth/logout", csrf: null);
        using var resNoCsrf = await client.SendAsync(logoutWithoutCsrf, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, resNoCsrf.StatusCode);

        // 3. Logout with CSRF header -> 204 NoContent
        var logoutWithCsrf = CreateRequest(HttpMethod.Post, "/api/auth/logout", csrf: "1");
        using var resWithCsrf = await client.SendAsync(logoutWithCsrf, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, resWithCsrf.StatusCode);

        // 4. Subsequent /me call should be 401 Unauthorized
        using var meRes = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, meRes.StatusCode);
    }

    [Fact]
    public async Task Request_WithEvilOrigin_Returns403()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/login",
            new LoginRequest(AdminEmail, AdminPassword),
            csrf: "1",
            origin: "https://evil.example");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal(403, problem.Status);
        Assert.Contains("Cross-origin", problem.Detail);
    }

    [Fact]
    public async Task Request_WithDifferentPortOrigin_Returns403()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/login",
            new LoginRequest(AdminEmail, AdminPassword),
            csrf: "1",
            origin: "http://localhost:5001");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal(403, problem.Status);
        Assert.Contains("Cross-origin", problem.Detail);
    }

    [Fact]
    public async Task Request_WithDifferentSchemeOrigin_Returns403()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/login",
            new LoginRequest(AdminEmail, AdminPassword),
            csrf: "1",
            origin: "https://localhost");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal(403, problem.Status);
        Assert.Contains("Cross-origin", problem.Detail);
    }

    [Fact]
    public async Task Request_WithSameOrigin_Succeeds()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/login",
            new LoginRequest(AdminEmail, AdminPassword),
            csrf: "1",
            origin: "http://localhost");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_BannedUser_Returns401_And_AuditsBannedOutcome()
    {
        const string bannedEmail = "banned_login@taklifnoma.uz";
        const string password = "ValidPassword123";

        using var factory = CreateFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = bannedEmail,
                Email = bannedEmail,
                EmailConfirmed = true,
                Status = UserStatus.Banned
            };
            var result = await userManager.CreateAsync(user, password);
            Assert.True(result.Succeeded);
        }

        using var client = factory.CreateClient();
        var request = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(bannedEmail, password));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Invalid email or password", body);

        await using var context = fixture.CreateContext();
        var audit = await context.AuditEvents
            .Where(e => e.Action == "auth.login.failure" && e.Outcome == "banned")
            .OrderByDescending(e => e.CreatedAt)
            .FirstOrDefaultAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(audit);
        Assert.NotNull(audit.Data);
        Assert.Contains(AuditService.HashEmail(bannedEmail), audit.Data);
    }

    [Fact]
    public async Task BannedUser_ExistingSession_IsSignedOutByValidatePrincipal()
    {
        const string activeEmail = "active_then_banned@taklifnoma.uz";
        const string password = "ValidPassword123";
        Guid userId;

        using var factory = CreateFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = activeEmail,
                Email = activeEmail,
                EmailConfirmed = true,
                Status = UserStatus.Active
            };
            var result = await userManager.CreateAsync(user, password);
            Assert.True(result.Succeeded);
            userId = user.Id;
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // 1. Login while active -> 200
        var loginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(activeEmail, password));
        using var loginRes = await client.SendAsync(loginReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // 2. Access /me -> 200
        using var me1 = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, me1.StatusCode);

        // 3. Ban the user in the database
        await using (var db = fixture.CreateContext())
        {
            var userToBan = await db.Users.FirstAsync(u => u.Id == userId, TestContext.Current.CancellationToken);
            userToBan.Status = UserStatus.Banned;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // 4. Access /me again -> OnValidatePrincipal detects Banned status, rejects principal, signs out -> 401
        using var me2 = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, me2.StatusCode);
    }

    [Fact]
    public async Task Signup_DisabledByDefault_Returns404()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/signup",
            new SignupRequest("new_guest@example.com", "Password12345"));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Signup_WhenEnabled_CreatesUserAndLogsIn()
    {
        using var factory = CreateFactory(b => b.UseSetting("Auth:AllowSignup", "true"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        const string newUserEmail = "signup_success@taklifnoma.uz";
        var request = CreateRequest(
            HttpMethod.Post,
            "/api/auth/signup",
            new SignupRequest(newUserEmail, "ValidPassword123", DisplayName: "New Guest"));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(me);
        Assert.Equal(newUserEmail, me.Email);
        Assert.Equal("New Guest", me.DisplayName);
        Assert.Contains(AppRoles.User, me.Roles);

        // Verify session cookie is present and valid
        using var meRes = await client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);

        await using var context = fixture.CreateContext();
        var userInDb = await context.Users.FirstOrDefaultAsync(u => u.Email == newUserEmail, TestContext.Current.CancellationToken);
        Assert.NotNull(userInDb);
        Assert.Equal(UserStatus.Active, userInDb.Status);
    }

    [Fact]
    public async Task ChangePassword_RoundTrip()
    {
        const string userEmail = "changepw_user@taklifnoma.uz";
        const string oldPassword = "OldPassword123";
        const string newPassword = "NewPassword456";

        using var factory = CreateFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = userEmail,
                Email = userEmail,
                EmailConfirmed = true,
                Status = UserStatus.Active
            };
            var result = await userManager.CreateAsync(user, oldPassword);
            Assert.True(result.Succeeded);
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // 1. Log in with old password
        var loginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(userEmail, oldPassword));
        using var loginRes = await client.SendAsync(loginReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // 2. Change password with invalid new password (< 10 chars or no letter/digit) -> 400
        var invalidReq = CreateRequest(HttpMethod.Post, "/api/auth/change-password", new ChangePasswordRequest(oldPassword, "1234567890"));
        using var invalidRes = await client.SendAsync(invalidReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // 3. Change password with valid new password -> 204
        var validReq = CreateRequest(HttpMethod.Post, "/api/auth/change-password", new ChangePasswordRequest(oldPassword, newPassword));
        using var validRes = await client.SendAsync(validReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, validRes.StatusCode);

        // 4. Login with old password fails -> 401
        using var client2 = factory.CreateClient();
        var oldLoginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(userEmail, oldPassword), ip: "192.0.2.101");
        using var oldLoginRes = await client2.SendAsync(oldLoginReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginRes.StatusCode);

        // 5. Login with new password succeeds -> 200
        var newLoginReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(userEmail, newPassword), ip: "192.0.2.102");
        using var newLoginRes = await client2.SendAsync(newLoginReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, newLoginRes.StatusCode);
    }

    [Fact]
    public async Task AuditEvents_RecordedForLoginSuccessAndFailure()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        const string testEmail = "audit_check@taklifnoma.uz";
        const string testIp = "198.51.100.12";
        const string testUa = "Taklifnoma-Test-Client/1.0";

        // Successful login
        var successReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword), ip: testIp);
        successReq.Headers.Add("User-Agent", testUa);
        using var successRes = await client.SendAsync(successReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, successRes.StatusCode);

        // Failed login
        var failReq = CreateRequest(HttpMethod.Post, "/api/auth/login", new LoginRequest(testEmail, "WrongPass123"), ip: testIp);
        failReq.Headers.Add("User-Agent", testUa);
        using var failRes = await client.SendAsync(failReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, failRes.StatusCode);

        await using var context = fixture.CreateContext();
        var events = await context.AuditEvents
            .Where(e => e.Action == "auth.login.success" || e.Action == "auth.login.failure")
            .OrderByDescending(e => e.CreatedAt)
            .Take(10)
            .ToListAsync(TestContext.Current.CancellationToken);

        var successEvent = events.FirstOrDefault(e => e.Action == "auth.login.success");
        Assert.NotNull(successEvent);
        Assert.Equal("success", successEvent.Outcome);
        Assert.NotNull(successEvent.ActorId);
        Assert.Equal(testIp, successEvent.Ip);
        Assert.Equal(testUa, successEvent.UserAgent);

        var failureEvent = events.FirstOrDefault(e => e.Action == "auth.login.failure");
        Assert.NotNull(failureEvent);
        Assert.Equal("failure", failureEvent.Outcome);
        Assert.Equal(testIp, failureEvent.Ip);
        Assert.Equal(testUa, failureEvent.UserAgent);

        // Verify privacy: plain email is NEVER in Data, only SHA-256 hash
        Assert.NotNull(failureEvent.Data);
        Assert.DoesNotContain(testEmail, failureEvent.Data);
        var expectedHash = AuditService.HashEmail(testEmail);
        Assert.Contains(expectedHash, failureEvent.Data);
    }
}
