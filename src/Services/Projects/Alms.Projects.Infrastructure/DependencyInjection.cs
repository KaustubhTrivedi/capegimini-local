using Alms.ServiceDefaults.Persistence;
using Alms.SharedKernel;
using Alms.Projects.Domain;
using Alms.Projects.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Projects.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "ProjectsDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<ProjectsDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IRepository<Project>>(sp => new EfRepository<Project>(sp.GetRequiredService<ProjectsDbContext>()));

        services.AddHealthChecks().AddDbContextCheck<ProjectsDbContext>("database");

        return services;
    }
}
