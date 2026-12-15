using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Alms.Auth;

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key);

public sealed record IssuedToken(string AccessToken, DateTime ExpiresAt);

/// <summary>Signs ALMS access tokens with the shared HMAC key from <see cref="JwtSettings"/>.</summary>
public sealed class JwtTokenFactory(JwtSettings jwt, TimeProvider time)
{
    public IssuedToken Create(IDictionary<string, object> claims, TimeSpan lifetime)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var expiresAt = now.Add(lifetime);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(jwt.Key, SecurityAlgorithms.HmacSha256),
            Claims = claims,
        });
        return new IssuedToken(token, expiresAt);
    }
}
