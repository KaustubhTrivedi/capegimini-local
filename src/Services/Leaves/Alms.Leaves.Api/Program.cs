using Alms.ServiceDefaults;
using Alms.Leaves.Application;
using Alms.Leaves.Infrastructure;
using Alms.Leaves.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "leaves");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<LeavesDbContext>();
await app.RunAsync();
