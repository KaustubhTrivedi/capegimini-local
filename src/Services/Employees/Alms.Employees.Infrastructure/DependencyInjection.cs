using Alms.ServiceDefaults.Persistence;
using Alms.SharedKernel;
using Alms.Employees.Domain.Entities;
using Alms.Employees.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Employees.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "EmployeesDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<EmployeesDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IRepository<Employee>>(sp => new EfRepository<Employee>(sp.GetRequiredService<EmployeesDbContext>()));

        services.AddHealthChecks().AddDbContextCheck<EmployeesDbContext>("database");

        return services;
    }
}
