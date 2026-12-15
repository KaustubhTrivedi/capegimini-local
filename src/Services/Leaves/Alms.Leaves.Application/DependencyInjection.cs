using Alms.Leaves.Application.LeaveRequests;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Leaves.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<LeaveRequestService>();
        return services;
    }
}
