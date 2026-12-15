using Alms.Auth;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Leaves.Api.Controllers;

[ApiController]
[Route("api/leaves/credits")]
[Authorize(Roles = Roles.AdminOrSystem)]
public sealed class LeaveCreditsController(ILeaveCreditService credits, TimeProvider time) : ControllerBase
{
    /// <summary>
    /// Runs the monthly credit now for <paramref name="year"/>/<paramref name="month"/> (default: the current
    /// UTC month). Employees already credited for that month are left alone.
    /// </summary>
    [HttpPost("run")]
    public Task<CreditRunResultDto> Run([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return credits.RunAsync(year ?? now.Year, month ?? now.Month, ct);
    }
}
