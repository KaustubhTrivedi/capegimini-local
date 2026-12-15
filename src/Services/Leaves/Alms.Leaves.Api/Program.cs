using Alms.ServiceDefaults;
using Alms.Leaves.Api;
using Alms.Leaves.Application;
using Alms.Leaves.Infrastructure;
using Alms.Leaves.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers(options => options.Filters.Add<ForbiddenExceptionFilter>());

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "leaves");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<LeavesDbContext>();
await app.RunAsync();

/// <summary>Entry point, public for API tests.</summary>
public partial class Program;
