using Alms.Auth;
using Microsoft.Extensions.Hosting;

namespace Alms.ServiceDefaults.Http;

/// <summary>
/// Mints short-lived tokens with role <see cref="Roles.System"/> for service-to-service calls that have no
/// user behind them (background jobs). Tokens are cached and renewed a minute before they expire.
/// </summary>
public sealed class SystemTokenProvider(JwtTokenFactory tokens, TimeProvider time, IHostEnvironment environment)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RenewBefore = TimeSpan.FromMinutes(1);

    private readonly Lock gate = new();
    private IssuedToken? current;

    public string GetToken()
    {
        lock (gate)
        {
            if (current is null || current.ExpiresAt - time.GetUtcNow().UtcDateTime < RenewBefore)
            {
                current = tokens.Create(new Dictionary<string, object>
                {
                    [AlmsClaims.Subject] = "system:" + environment.ApplicationName,
                    [AlmsClaims.Name] = environment.ApplicationName,
                    [AlmsClaims.Role] = Roles.System,
                }, Lifetime);
            }
            return current.AccessToken;
        }
    }
}
