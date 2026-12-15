using Alms.Identity.Application.UserAccounts;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserAccountService>();
        return services;
    }
}
