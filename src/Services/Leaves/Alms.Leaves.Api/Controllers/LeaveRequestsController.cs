using Alms.Auth;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Alms.Leaves.Api.Controllers;

/// <summary>
/// Leave requests. Every endpoint needs a signed-in caller (Program.cs). The employee is always the
/// caller's <c>employeeId</c> claim, never a value from the body.
/// </summary>
[ApiController]
[Route("api/leaves")]
public sealed class LeaveRequestsController(ILeaveRequestService service) : ControllerBase
{
    private LeaveActor Actor => new(
        User.GetEmployeeId(),
        User.Identity?.Name ?? User.FindFirst(AlmsClaims.Subject)?.Value ?? "unknown",
        User.IsInRole(Roles.Admin));

    /// <summary>The caller's own leave requests, newest first.</summary>
    [HttpGet("mine")]
    public Task<IReadOnlyList<LeaveRequestDto>> Mine(CancellationToken ct) => service.ListMineAsync(Actor, ct);

    /// <summary>The caller's balance: available, pending days, credited and taken this year.</summary>
    [HttpGet("balance")]
    public Task<LeaveBalanceDto> Balance(CancellationToken ct) => service.GetBalanceAsync(Actor, ct);

    /// <summary>Pending requests to review: all for Admin, the caller's direct reports' otherwise.</summary>
    [HttpGet("pending")]
    public Task<IReadOnlyList<LeaveRequestDto>> Pending(CancellationToken ct) => service.ListPendingAsync(Actor, ct);

    /// <summary>
    /// Approved leave of an employee overlapping a range: <c>from</c>+<c>to</c>, or <c>year</c> (+<c>month</c>),
    /// default the current month. <c>employeeId</c> defaults to the caller. Admin: anyone; manager: direct
    /// reports; everyone: themselves.
    /// </summary>
    [HttpGet("summary")]
    public Task<LeaveSummaryDto> Summary([FromQuery] Guid? employeeId, [FromQuery] int? year, [FromQuery] int? month,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        => service.GetSummaryAsync(Actor, employeeId, year, month, from, to, ct);

    /// <summary>
    /// Contract for the Attendance service: <c>{ "hasLeave": true }</c> when a Pending or Approved request of
    /// the employee covers <paramref name="date"/> (yyyy-MM-dd). Any signed-in caller, including System.
    /// </summary>
    [HttpGet("check")]
    public Task<LeaveCheckDto> Check([FromQuery, BindRequired] Guid employeeId, [FromQuery, BindRequired] DateOnly date,
        CancellationToken ct) => service.CheckAsync(employeeId, date, ct);

    /// <summary>One request: the caller's own, a direct report's, or any for Admin.</summary>
    [HttpGet("{id:guid}")]
    public Task<LeaveRequestDto> Get(Guid id, CancellationToken ct) => service.GetAsync(Actor, id, ct);

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create(SaveLeaveRequestRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(Actor, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Change the caller's own Pending request.</summary>
    [HttpPut("{id:guid}")]
    public Task<LeaveRequestDto> Update(Guid id, SaveLeaveRequestRequest request, CancellationToken ct)
        => service.UpdateAsync(Actor, id, request, ct);

    /// <summary>Cancel the caller's own Pending request (kept with status Cancelled).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await service.CancelAsync(Actor, id, ct);
        return NoContent();
    }

    /// <summary>The employee's manager or an Admin approves; the days are deducted from the balance.</summary>
    [HttpPost("{id:guid}/approve")]
    public Task<LeaveRequestDto> Approve(Guid id, ReviewLeaveRequest? body, CancellationToken ct)
        => service.ApproveAsync(Actor, id, body?.Comment, ct);

    /// <summary>The employee's manager or an Admin rejects with a comment.</summary>
    [HttpPost("{id:guid}/reject")]
    public Task<LeaveRequestDto> Reject(Guid id, ReviewLeaveRequest? body, CancellationToken ct)
        => service.RejectAsync(Actor, id, body?.Comment, ct);
}
