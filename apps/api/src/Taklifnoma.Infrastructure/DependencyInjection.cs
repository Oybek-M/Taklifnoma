using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Taklifnoma.Application.Common;
using Taklifnoma.Application.Documents;
using Taklifnoma.Application.Invitations;
using Taklifnoma.Application.Media;
using Taklifnoma.Application.Rsvp;
using Taklifnoma.Application.Security;
using Taklifnoma.Application.Wishes;
using Taklifnoma.Domain;
using Taklifnoma.Infrastructure.Identity;
using Taklifnoma.Infrastructure.Persistence;
using Taklifnoma.Infrastructure.Security;
using Taklifnoma.Infrastructure.Services;
using Taklifnoma.Infrastructure.Storage;

namespace Taklifnoma.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Name of the health check tag that <c>/health/ready</c> selects.</summary>
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "The connection string 'ConnectionStrings:Default' is not configured. "
                + "Set it with the ConnectionStrings__Default environment variable.");

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<EntityStampInterceptor>();
        services.AddHttpContextAccessor();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IdentitySeeder>();

        services.AddSingleton(sp =>
        {
            var env = sp.GetService<IWebHostEnvironment>();
            var isTest = env != null && (env.EnvironmentName == "Testing" || env.EnvironmentName == "Test");
            if (isTest)
            {
                return ValidateContext.FromEmbeddedRegistry() ?? new ValidateContext();
            }

            return ValidateContext.LoadRequiredEmbeddedRegistry();
        });

        services.AddScoped<ISlugService, SlugService>();
        services.AddScoped<IInvitationService, InvitationService>();

        var ipHashKey = configuration["Security:IpHashKey"];
        var isProduction = string.Equals(configuration["ASPNETCORE_ENVIRONMENT"], Environments.Production, StringComparison.OrdinalIgnoreCase)
            || string.Equals(configuration["DOTNET_ENVIRONMENT"], Environments.Production, StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(ipHashKey))
        {
            if (isProduction)
            {
                throw new InvalidOperationException("Security:IpHashKey is required in Production environment.");
            }

            ipHashKey = "dev-fixed-ip-hash-secret-key-32-chars-long!";
        }

        services.AddSingleton<IIpHasher>(new HmacIpHasher(ipHashKey));
        services.AddScoped<IRsvpService, RsvpService>();
        services.AddScoped<IWishesService, WishesService>();

        services.Configure<MediaOptions>(configuration.GetSection(MediaOptions.SectionName));
        services.AddSingleton<IBlobStore, LocalDiskBlobStore>();
        services.AddScoped<IAudioIngestService, AudioIngestService>();
        services.AddScoped<IMediaService, MediaService>();

        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(provider.GetRequiredService<EntityStampInterceptor>()));

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(name: "database", tags: [ReadyTag]);

        // ASP.NET Core Identity configuration
        services.AddIdentityCore<AppUser>(options =>
        {
            // Password policy: minimum 10 characters, at least 1 letter and 1 digit.
            // Other character classes are not required.
            options.Password.RequiredLength = 10;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 1;

            // Lockout: 5 failed attempts -> 15 minutes, also enabled for new users.
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

            // User: unique email required for this MVP
            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders()
        .AddPasswordValidator<RequireLetterPasswordValidator>();

        // Cookie authentication configuration
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
            options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
        })
        .AddCookie(IdentityConstants.ApplicationScheme);

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IWebHostEnvironment>((options, env) =>
            {
                var isDev = env.IsDevelopment();
                options.Cookie.Name = isDev ? "tk_auth" : "__Host-tk";
                options.Cookie.SecurePolicy = isDev ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.Path = "/";
                options.Cookie.Domain = null;
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);

                // No redirects: return 401/403 with ProblemDetails JSON
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "Unauthorized",
                        Detail = "Authentication is required to access this resource."
                    }, options: null, contentType: "application/problem+json");
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Detail = "You do not have permission to access this resource."
                    }, options: null, contentType: "application/problem+json");
                };

                // Check banned status on every authenticated cookie request
                options.Events.OnValidatePrincipal = async context =>
                {
                    if (context.Principal == null)
                    {
                        return;
                    }

                    var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                    var user = await userManager.GetUserAsync(context.Principal);
                    if (user == null || user.Status == UserStatus.Banned)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    }
                };

                options.Events.OnRedirectToLogout = _ => Task.CompletedTask;
                options.Events.OnRedirectToReturnUrl = _ => Task.CompletedTask;
            });

        // Authorization policies: RequireSuperAdmin and RequireAdmin
        services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireSuperAdmin", policy => policy.RequireRole(AppRoles.SuperAdmin));
            options.AddPolicy("RequireAdmin", policy => policy.RequireRole(AppRoles.SuperAdmin, AppRoles.Admin));
        });

        return services;
    }
}
