using Alms.Employees.Application.Interfaces;
using Alms.Employees.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Employees.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IEmployeeService, EmployeeService>();
        return services;
    }
}
