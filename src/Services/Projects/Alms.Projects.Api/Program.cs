using Alms.ServiceDefaults;
using Alms.Projects.Application;
using Alms.Projects.Infrastructure;
using Alms.Projects.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "projects");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<ProjectsDbContext>();
await app.RunAsync();
