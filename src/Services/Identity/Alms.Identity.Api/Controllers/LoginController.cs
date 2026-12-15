using Alms.Identity.Application.UserAccounts;
using Alms.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Alms.Identity.Api.Controllers;

[ApiController]
[Route("api/auth/login")]
public sealed class LoginController(UserAccountService users, JwtSettings jwt) : ControllerBase
{
    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.AuthenticateAsync(request, ct);
        if (user is null)
            return Problem(statusCode: 401, detail: "The username or password is incorrect.");

        var expiresAt = DateTime.UtcNow.AddHours(8);
        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(jwt.Key, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(), ["name"] = user.UserName, ["role"] = user.Role
            }
        });
        return Ok(new { accessToken, expiresAt, user });
    }
}
