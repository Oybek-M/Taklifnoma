using Microsoft.EntityFrameworkCore;
using Taklifnoma.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Taklifnoma.Api.Tests;

public class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("taklifnoma_test")
        .WithUsername("taklifnoma")
        .WithPassword("change-me")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(new EntityStampInterceptor(TimeProvider.System))
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(new EntityStampInterceptor(TimeProvider.System))
            .Options;

        return new AppDbContext(options);
    }
}
