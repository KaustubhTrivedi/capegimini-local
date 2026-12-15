using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Application.Options;
using Alms.Leaves.Infrastructure.Clients;
using Alms.Leaves.Infrastructure.Data;
using Alms.Leaves.Infrastructure.Jobs;
using Alms.Leaves.Infrastructure.Repositories;
using Alms.ServiceDefaults.Http;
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

        services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
        services.AddScoped<ILeaveBalanceRepository, LeaveBalanceRepository>();
        services.AddServiceClient<IEmployeesClient, EmployeesClient>(configuration, "Employees");

        var credit = new LeaveCreditOptions();
        configuration.GetSection(LeaveCreditOptions.SectionName).Bind(credit);
        services.AddSingleton(credit);

        // Leaves:CreditJob:Enabled = false turns off the scheduled credit (POST /api/leaves/credits/run still works).
        if (configuration.GetValue("Leaves:CreditJob:Enabled", true))
            services.AddHostedService<MonthlyCreditJob>();

        services.AddHealthChecks().AddDbContextCheck<LeavesDbContext>("database");

        return services;
    }
}
