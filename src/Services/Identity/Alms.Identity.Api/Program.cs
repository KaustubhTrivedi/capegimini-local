using Alms.ServiceDefaults;
using Alms.Identity.Application;
using Alms.Identity.Infrastructure;
using Alms.Identity.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "auth");
app.MapControllers();

await app.MigrateDatabaseAsync<IdentityDbContext>();
await app.RunAsync();
