using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Application.Options;
using Alms.Leaves.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Leaves.Application.Services;

/// <summary>
/// Monthly leave credit by grade (<see cref="LeaveCreditOptions.MonthlyCredit"/>). Each employee gets one
/// <see cref="LeaveCredit"/> ledger row per month; the unique (EmployeeId, Year, Month) index makes a
/// second run, or a run on another instance, add nothing.
/// </summary>
public sealed class LeaveCreditService(
    IEmployeesClient employees,
    ILeaveBalanceRepository balances,
    LeaveCreditOptions options,
    TimeProvider time) : ILeaveCreditService
{
    private const int MaxAttempts = 3;

    public async Task<CreditRunResultDto> RunAsync(int year, int month, CancellationToken ct)
    {
        if (year is < 2000 or > 2100) throw new DomainException("Year must be between 2000 and 2100.");
        if (month is < 1 or > 12) throw new DomainException("Month must be between 1 and 12.");

        var people = await employees.ListAsync(ct);
        int credited = 0, already = 0;
        var skipped = new List<SkippedCreditDto>();

        foreach (var employee in people)
        {
            var days = options.DaysFor(employee.Grade);
            if (days is not > 0)
            {
                skipped.Add(new SkippedCreditDto(employee.Id, employee.EmployeeCode, employee.Grade,
                    days is null ? "No monthly credit is configured for this grade." : "The grade's monthly credit is zero."));
                continue;
            }

            switch (await CreditAsync(employee, year, month, days.Value, ct))
            {
                case true: credited++; break;
                case false: already++; break;
                case null:
                    skipped.Add(new SkippedCreditDto(employee.Id, employee.EmployeeCode, employee.Grade,
                        "The balance kept changing during the credit. The next run will retry."));
                    break;
            }
        }

        return new CreditRunResultDto(year, month, credited, already, skipped);
    }

    /// <returns>True when credited now, false when already credited, null after repeated conflicts.</returns>
    private async Task<bool?> CreditAsync(EmployeeDto employee, int year, int month, decimal days, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            if (await balances.HasCreditAsync(employee.Id, year, month, ct)) return false;

            var now = time.GetUtcNow().UtcDateTime;
            var balance = await balances.GetAsync(employee.Id, ct);
            if (balance is null)
            {
                balance = LeaveBalance.Open(employee.Id, now);
                balances.Add(balance);
            }
            balance.Credit(days, now);
            balances.AddCredit(LeaveCredit.Create(employee.Id, year, month, employee.Grade!, days, now));

            // Duplicate or Conflict: another run got there first; check again with fresh data.
            if (await balances.TrySaveCreditAsync(ct) == CreditSaveResult.Saved) return true;
        }
        return null;
    }
}
