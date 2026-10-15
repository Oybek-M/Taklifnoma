using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Taklifnoma.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

// Liveness has no dependencies: it only proves the process answers.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

// Readiness also checks the database.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains(DependencyInjection.ReadyTag),
});

app.Run();

// Makes the entry point visible to the integration tests.
public partial class Program;
