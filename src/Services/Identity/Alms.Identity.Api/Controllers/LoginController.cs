using Alms.Auth;
using Alms.Identity.Application.DTOs;
using Alms.Identity.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Identity.Api.Controllers;

[ApiController]
[Route("api/auth/login")]
public sealed class LoginController(IUserAccountService users, JwtTokenFactory tokens) : ControllerBase
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    [HttpPost, AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.AuthenticateAsync(request, ct);
        if (user is null)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "The username or password is incorrect.");

        var claims = new Dictionary<string, object>
        {
            [AlmsClaims.Subject] = user.Id.ToString(),
            [AlmsClaims.Name] = user.UserName,
            [AlmsClaims.Role] = user.Role,
        };
        if (user.EmployeeId is { } employeeId)
            claims[AlmsClaims.EmployeeId] = employeeId.ToString();

        var token = tokens.Create(claims, Lifetime);
        return new LoginResponse(token.AccessToken, token.ExpiresAt, user);
    }
}
