using Alms.Projects.Application.Interfaces;
using Alms.Projects.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Projects.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        return services;
    }
}
