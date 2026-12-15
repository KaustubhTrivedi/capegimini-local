using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Interfaces;
using Alms.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Attendance.Api.Controllers;

/// <summary>
/// Attendance entries. Every endpoint needs a signed-in user (Program.cs); the employee always comes from the
/// token's employeeId claim. Ownership, manager and admin checks live in the application service.
/// </summary>
[ApiController]
[Route("api/attendance")]
public sealed class AttendanceController(IAttendanceService service) : ControllerBase
{
    /// <summary>The caller's own entries between from and to (inclusive; default: the current month).</summary>
    [HttpGet("mine")]
    public Task<IReadOnlyList<AttendanceEntryDto>> Mine([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        => service.ListMineAsync(Caller(), from, to, ct);

    /// <summary>Pending entries: all for Admin, the caller's direct reports otherwise.</summary>
    [HttpGet("pending")]
    public Task<IReadOnlyList<AttendanceEntryDto>> Pending(CancellationToken ct) => service.ListPendingAsync(Caller(), ct);

    /// <summary>Entries on a project code for the day, ISO week or month containing date (Admin: all; manager: reports).</summary>
    [HttpGet("projects/{projectCode}")]
    public Task<ProjectAttendanceDto> Project(
        string projectCode, [FromQuery] string? period, [FromQuery] DateOnly? date, CancellationToken ct)
        => service.GetProjectAttendanceAsync(Caller(), projectCode, period, date, ct);

    [HttpGet("{id:guid}")]
    public Task<AttendanceEntryDto> Get(Guid id, CancellationToken ct) => service.GetAsync(Caller(), id, ct);

    [HttpPost]
    public async Task<ActionResult<AttendanceEntryDto>> Create(SaveAttendanceEntryRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(Caller(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public Task<AttendanceEntryDto> Update(Guid id, SaveAttendanceEntryRequest request, CancellationToken ct)
        => service.UpdateAsync(Caller(), id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(Caller(), id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    public Task<AttendanceEntryDto> Approve(Guid id, [FromBody] ReviewAttendanceRequest? request, CancellationToken ct)
        => service.ApproveAsync(Caller(), id, request ?? new ReviewAttendanceRequest(null), ct);

    [HttpPost("{id:guid}/reject")]
    public Task<AttendanceEntryDto> Reject(Guid id, ReviewAttendanceRequest request, CancellationToken ct)
        => service.RejectAsync(Caller(), id, request, ct);

    private Caller Caller() => new(
        Guid.TryParse(User.FindFirst(AlmsClaims.Subject)?.Value, out var userId) ? userId : Guid.Empty,
        User.GetEmployeeId(),
        User.IsInRole(Roles.Admin));
}
