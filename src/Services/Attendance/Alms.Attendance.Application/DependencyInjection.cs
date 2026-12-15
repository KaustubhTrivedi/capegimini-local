using Alms.Attendance.Application.AttendanceEntries;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Attendance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AttendanceEntryService>();
        return services;
    }
}
