using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Leaves.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILeaveRequestService, LeaveRequestService>();
        return services;
    }
}
