using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Alms.ServiceDefaults;

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key);

public static class JwtAuthentication
{
    public static void AddJwtAuthentication(this WebApplicationBuilder builder)
    {
        string Required(string name) => builder.Configuration[$"Jwt:{name}"] is { Length: > 0 } value
            ? value : throw new InvalidOperationException($"Configure Jwt:{name}.");
        var key = Encoding.UTF8.GetBytes(Required("SigningKey"));
        if (key.Length < 32) throw new InvalidOperationException("Jwt:SigningKey needs at least 32 bytes.");
        var jwt = new JwtSettings(Required("Issuer"), Required("Audience"), new SymmetricSecurityKey(key));
        builder.Services.AddSingleton(jwt);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = jwt.Key,
                ValidateIssuerSigningKey = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = "role",
                NameClaimType = "name"
            };
        });
        builder.Services.AddAuthorization();
    }
}
