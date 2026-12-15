using Alms.ServiceDefaults.Persistence;
using Alms.SharedKernel;
using Alms.Leaves.Domain.Entities;
using Alms.Leaves.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Leaves.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "LeavesDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<LeavesDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IRepository<LeaveRequest>>(sp => new EfRepository<LeaveRequest>(sp.GetRequiredService<LeavesDbContext>()));

        services.AddHealthChecks().AddDbContextCheck<LeavesDbContext>("database");

        return services;
    }
}
