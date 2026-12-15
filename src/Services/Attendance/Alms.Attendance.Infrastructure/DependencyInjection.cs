using Alms.Attendance.Application.Interfaces;
using Alms.Attendance.Domain.Entities;
using Alms.Attendance.Infrastructure.Clients;
using Alms.Attendance.Infrastructure.Data;
using Alms.ServiceDefaults.Http;
using Alms.ServiceDefaults.Persistence;
using Alms.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Attendance.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "AttendanceDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<AttendanceDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IRepository<AttendanceEntry>>(sp => new EfRepository<AttendanceEntry>(sp.GetRequiredService<AttendanceDbContext>()));

        services.AddServiceClient<IProjectsClient, ProjectsClient>(configuration, "Projects");
        services.AddServiceClient<IEmployeesClient, EmployeesClient>(configuration, "Employees");
        services.AddServiceClient<ILeavesClient, LeavesClient>(configuration, "Leaves");

        services.AddHealthChecks().AddDbContextCheck<AttendanceDbContext>("database");

        return services;
    }
}
