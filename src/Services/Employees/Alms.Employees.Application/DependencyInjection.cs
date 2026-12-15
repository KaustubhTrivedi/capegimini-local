using Alms.Employees.Application.Employees;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Employees.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<EmployeeService>();
        return services;
    }
}
