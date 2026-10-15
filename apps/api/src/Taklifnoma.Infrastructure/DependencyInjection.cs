using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taklifnoma.Infrastructure.Persistence;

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

        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(provider.GetRequiredService<EntityStampInterceptor>()));

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(name: "database", tags: [ReadyTag]);

        return services;
    }
}
