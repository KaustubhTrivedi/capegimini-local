using Alms.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Scalar.AspNetCore;

namespace Alms.ServiceDefaults;

public static class ServiceDefaultsExtensions
{
    public static WebApplicationBuilder AddServiceDefaults(this WebApplicationBuilder builder)
    {
        builder.AddJwtAuthentication();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddOpenApi();
        builder.Services.AddHealthChecks();
        return builder;
    }

    /// <summary>
    /// Maps exception handling, OpenAPI (Development only) and health checks.
    /// Health is exposed at /health (container probes) and /api/{routePrefix}/health (through the gateway).
    /// </summary>
    public static WebApplication MapServiceDefaults(this WebApplication app, string routePrefix)
    {
        app.UseExceptionHandler();
        app.UseAuthentication();
        app.UseAuthorization();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.MapHealthChecks("/health");
        app.MapHealthChecks($"/api/{routePrefix}/health");
        return app;
    }

    /// <summary>
    /// Applies pending EF Core (code-first) migrations when Database:MigrateOnStartup is true.
    /// Retries while SQL Server is still starting.
    /// </summary>
    public static async Task MigrateDatabaseAsync<TContext>(this WebApplication app) where TContext : DbContext
    {
        if (!app.Configuration.GetValue("Database:MigrateOnStartup", false))
            return;

        const int maxAttempts = 12;
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                await db.Database.MigrateAsync();
                logger.LogInformation("Database for {Context} is up to date", typeof(TContext).Name);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Migration attempt {Attempt}/{Max} failed, retrying in 5s", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }
}
