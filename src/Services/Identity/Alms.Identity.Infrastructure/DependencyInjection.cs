using Alms.ServiceDefaults.Persistence;
using Alms.SharedKernel;
using Alms.Identity.Domain;
using Alms.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Identity.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "IdentityDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IRepository<UserAccount>>(sp => new EfRepository<UserAccount>(sp.GetRequiredService<IdentityDbContext>()));

        services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>("database");

        return services;
    }
}
