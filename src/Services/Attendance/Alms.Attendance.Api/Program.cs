using Alms.ServiceDefaults;
using Alms.Attendance.Api;
using Alms.Attendance.Application;
using Alms.Attendance.Infrastructure;
using Alms.Attendance.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers(options => options.Filters.Add<ForbiddenExceptionFilter>());

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "attendance");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<AttendanceDbContext>();
await app.RunAsync();
