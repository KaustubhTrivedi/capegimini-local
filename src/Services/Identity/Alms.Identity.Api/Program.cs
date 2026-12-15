using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Alms.Identity.Domain;
using Alms.Identity.Application.UserAccounts;
using Alms.ServiceDefaults;
using Alms.Identity.Application;
using Alms.Identity.Infrastructure;
using Alms.Identity.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.MapServiceDefaults(routePrefix: "auth");
app.MapControllers().RequireAuthorization();

await app.MigrateDatabaseAsync<IdentityDbContext>();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    if (!await db.UserAccounts.AnyAsync())
    {
        var seed = app.Configuration.GetSection("Identity:SeedAdmin");
        var users = scope.ServiceProvider.GetRequiredService<UserAccountService>();
        await users.CreateAsync(new CreateUserAccountRequest(
            seed["UserName"] ?? throw new InvalidOperationException("Configure the seed username."),
            "admin@alms.local", "Admin",
            seed["Password"] ?? throw new InvalidOperationException("Configure the seed password."),
            null), CancellationToken.None);
    }
}
await app.RunAsync();
