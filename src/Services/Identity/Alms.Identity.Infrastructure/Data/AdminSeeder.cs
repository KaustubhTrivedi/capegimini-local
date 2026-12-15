using Alms.Identity.Application.DTOs;
using Alms.Identity.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Alms.Identity.Infrastructure.Data;

/// <summary>
/// Creates the first administrator from Identity:SeedAdmin when the user table is empty.
/// Never changes an existing account, so editing the settings later does not reset a password.
/// </summary>
public sealed class AdminSeeder(
    IdentityDbContext db,
    IUserAccountService users,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.UserAccounts.AnyAsync(ct))
            return;

        var seed = configuration.GetSection("Identity:SeedAdmin");
        var userName = seed["UserName"] is { Length: > 0 } name
            ? name : throw new InvalidOperationException("Configure Identity:SeedAdmin:UserName.");
        var password = seed["Password"] is { Length: > 0 } secret
            ? secret : throw new InvalidOperationException("Configure Identity:SeedAdmin:Password.");

        await users.CreateAsync(new CreateUserAccountRequest(userName, "admin@alms.local", "Admin", password, null), ct);
        logger.LogInformation("Seeded administrator {UserName}", userName);
    }
}
