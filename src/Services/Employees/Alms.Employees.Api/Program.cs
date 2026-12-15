using Alms.ServiceDefaults;
using Alms.Employees.Application;
using Alms.Employees.Infrastructure;
using Alms.Employees.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "employees");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<EmployeesDbContext>();
await app.RunAsync();
