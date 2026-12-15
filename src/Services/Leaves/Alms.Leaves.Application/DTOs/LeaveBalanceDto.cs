namespace Alms.Leaves.Application.DTOs;

/// <param name="Available">Days left after approved leave.</param>
/// <param name="PendingDays">Working days in pending requests (not yet deducted).</param>
/// <param name="Requestable">Available minus PendingDays: the most a new request can ask for.</param>
/// <param name="CreditedThisYear">Monthly credits received in <paramref name="Year"/>.</param>
/// <param name="TakenThisYear">Working days of approved leave that fall in <paramref name="Year"/>.</param>
public sealed record LeaveBalanceDto(
    Guid EmployeeId,
    int Year,
    decimal Available,
    int PendingDays,
    decimal Requestable,
    decimal CreditedThisYear,
    int TakenThisYear);
