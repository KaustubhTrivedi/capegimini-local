using Alms.Projects.Application.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Projects.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProjectService>();
        return services;
    }
}
