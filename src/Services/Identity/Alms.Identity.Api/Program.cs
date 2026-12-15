using Alms.ServiceDefaults;
using Alms.Identity.Application;
using Alms.Identity.Infrastructure;
using Alms.Identity.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "auth");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<IdentityDbContext>();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync();

await app.RunAsync();
