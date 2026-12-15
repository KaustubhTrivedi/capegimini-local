using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Alms.Auth;

public static class JwtAuthentication
{
    /// <summary>
    /// Validates bearer tokens signed with Jwt:SigningKey (HS256, at least 32 bytes) for Jwt:Issuer and
    /// Jwt:Audience, and registers <see cref="JwtSettings"/> and <see cref="JwtTokenFactory"/>.
    /// </summary>
    public static WebApplicationBuilder AddJwtAuthentication(this WebApplicationBuilder builder)
    {
        string Required(string name) => builder.Configuration[$"Jwt:{name}"] is { Length: > 0 } value
            ? value : throw new InvalidOperationException($"Configure Jwt:{name}.");
        var key = Encoding.UTF8.GetBytes(Required("SigningKey"));
        if (key.Length < 32) throw new InvalidOperationException("Jwt:SigningKey needs at least 32 bytes.");
        var jwt = new JwtSettings(Required("Issuer"), Required("Audience"), new SymmetricSecurityKey(key));

        builder.Services.AddSingleton(jwt);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<JwtTokenFactory>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = CreateValidationParameters(jwt);
        });
        builder.Services.AddAuthorization();
        return builder;
    }

    public static TokenValidationParameters CreateValidationParameters(JwtSettings jwt) => new()
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = jwt.Key,
        ValidateIssuerSigningKey = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = AlmsClaims.Role,
        NameClaimType = AlmsClaims.Name,
    };
}
