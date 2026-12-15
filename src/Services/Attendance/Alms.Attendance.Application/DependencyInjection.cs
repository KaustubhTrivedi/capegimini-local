using Alms.Attendance.Application.Interfaces;
using Alms.Attendance.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Attendance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAttendanceEntryService, AttendanceEntryService>();
        return services;
    }
}
