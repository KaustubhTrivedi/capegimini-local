using Alms.SharedKernel;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Application.Services;

/// <summary>
/// Leave requests, balances and reports. The employee always comes from the caller's token
/// (<see cref="LeaveActor"/>), never from a request body.
/// </summary>
public sealed class LeaveRequestService(
    ILeaveRequestRepository requests,
    ILeaveBalanceRepository balances,
    IEmployeesClient employees,
    TimeProvider time) : ILeaveRequestService
{
    /// <summary>Longest range a summary may cover.</summary>
    public const int MaxSummaryDays = 3660;

    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<IReadOnlyList<LeaveRequestDto>> ListMineAsync(LeaveActor actor, CancellationToken ct)
    {
        var items = await requests.ListByEmployeeAsync(RequireEmployee(actor), ct);
        return items.OrderByDescending(r => r.StartDate).ThenByDescending(r => r.CreatedAt).Select(r => ToDto(r)).ToList();
    }

    public async Task<LeaveRequestDto> GetAsync(LeaveActor actor, Guid id, CancellationToken ct)
    {
        var request = await Find(id, ct);
        if (request.EmployeeId != actor.EmployeeId && !actor.IsAdmin && !await IsManagerOfAsync(actor, request.EmployeeId, ct))
            throw new ForbiddenException("You can only view your own leave requests and those of your reports.");
        return ToDto(request);
    }

    public async Task<LeaveRequestDto> CreateAsync(LeaveActor actor, SaveLeaveRequestRequest body, CancellationToken ct)
    {
        var employeeId = RequireEmployee(actor);
        var request = LeaveRequest.Create(employeeId, ParseType(body.LeaveType), body.StartDate, body.EndDate, body.Reason, Now);
        await EnsureAllowedAsync(request, exceptId: null, ct);
        requests.Add(request);
        await requests.SaveChangesAsync(ct);
        return ToDto(request);
    }

    public async Task<LeaveRequestDto> UpdateAsync(LeaveActor actor, Guid id, SaveLeaveRequestRequest body, CancellationToken ct)
    {
        var request = await FindOwn(actor, id, ct);
        request.Update(ParseType(body.LeaveType), body.StartDate, body.EndDate, body.Reason, Now);
        await EnsureAllowedAsync(request, exceptId: request.Id, ct);
        await requests.SaveChangesAsync(ct);
        return ToDto(request);
    }

    public async Task CancelAsync(LeaveActor actor, Guid id, CancellationToken ct)
    {
        var request = await FindOwn(actor, id, ct);
        request.Cancel(Now);
        await requests.SaveChangesAsync(ct);
    }

    public async Task<LeaveBalanceDto> GetBalanceAsync(LeaveActor actor, CancellationToken ct)
    {
        var employeeId = RequireEmployee(actor);
        var year = Today.Year;
        var balance = await balances.GetAsync(employeeId, ct);
        var available = balance?.Available ?? 0;
        var pending = await requests.PendingDaysAsync(employeeId, null, ct);
        var credited = await balances.CreditedDaysAsync(employeeId, year, ct);
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);
        var taken = (await requests.ListApprovedOverlappingAsync(employeeId, yearStart, yearEnd, ct))
            .Sum(r => WorkingDays.CountWithin(r.StartDate, r.EndDate, yearStart, yearEnd));
        return new LeaveBalanceDto(employeeId, year, available, pending, available - pending, credited, taken);
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> ListPendingAsync(LeaveActor actor, CancellationToken ct)
    {
        IReadOnlyList<EmployeeDto> people;
        IReadOnlyList<LeaveRequest> pending;
        if (actor.IsAdmin)
        {
            pending = await requests.ListPendingAsync(null, ct);
            people = pending.Count == 0 ? [] : await employees.ListAsync(ct);
        }
        else
        {
            if (actor.EmployeeId is not { } managerId) return [];
            people = await employees.ListReportsAsync(managerId, ct);
            if (people.Count == 0) return [];
            pending = await requests.ListPendingAsync(people.Select(p => p.Id).ToList(), ct);
        }

        var names = people.ToDictionary(p => p.Id, p => p.FullName);
        return pending
            .OrderBy(r => r.StartDate).ThenBy(r => r.CreatedAt)
            .Select(r => ToDto(r, names.GetValueOrDefault(r.EmployeeId)))
            .ToList();
    }

    public Task<LeaveRequestDto> ApproveAsync(LeaveActor actor, Guid id, string? comment, CancellationToken ct) =>
        ReviewAsync(actor, id, async request =>
        {
            var balance = await balances.GetAsync(request.EmployeeId, ct)
                ?? throw new DomainException("The employee has no leave balance yet, so the request cannot be approved.");
            balance.Deduct(request.Days, Now);
            request.Approve(actor.UserName, comment, Now);
        }, ct);

    public Task<LeaveRequestDto> RejectAsync(LeaveActor actor, Guid id, string? comment, CancellationToken ct) =>
        ReviewAsync(actor, id, request =>
        {
            request.Reject(actor.UserName, comment, Now);
            return Task.CompletedTask;
        }, ct);

    public async Task<LeaveSummaryDto> GetSummaryAsync(LeaveActor actor, Guid? employeeId, int? year, int? month,
        DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var (start, end) = ResolveRange(year, month, from, to);
        var targetId = employeeId ?? RequireEmployee(actor);

        // Admin: anyone. Employee: themselves. Manager: their direct reports.
        var employee = await employees.GetAsync(targetId, ct);
        if (targetId != actor.EmployeeId && !actor.IsAdmin
            && (actor.EmployeeId is null || employee?.ManagerId != actor.EmployeeId))
            throw new ForbiddenException("You can only view your own leave and that of your direct reports.");

        var approved = await requests.ListApprovedOverlappingAsync(targetId, start, end, ct);
        var items = approved
            .OrderBy(r => r.StartDate)
            .Select(r => new LeaveSummaryItemDto(r.Id, r.LeaveType.ToString(), r.StartDate, r.EndDate, r.Days,
                WorkingDays.CountWithin(r.StartDate, r.EndDate, start, end), r.Reason, r.ReviewedBy, r.ReviewedAt))
            .ToList();
        var byType = items.GroupBy(i => i.LeaveType).ToDictionary(g => g.Key, g => g.Sum(i => i.DaysInRange));
        return new LeaveSummaryDto(targetId, employee?.FullName, start, end, items.Sum(i => i.DaysInRange), byType, items);
    }

    public async Task<LeaveCheckDto> CheckAsync(Guid employeeId, DateOnly date, CancellationToken ct) =>
        new(await requests.HasActiveOverlapAsync(employeeId, date, date, null, ct));

    /// <summary>Summary range: from+to, else a month of a year, else a whole year, else the current month.</summary>
    public (DateOnly From, DateOnly To) ResolveRange(int? year, int? month, DateOnly? from, DateOnly? to)
    {
        if (from is not null || to is not null)
        {
            if (from is not { } f || to is not { } t) throw new DomainException("Give both a from date and a to date.");
            if (year is not null || month is not null) throw new DomainException("Give either a date range or a year and month, not both.");
            if (t < f) throw new DomainException("The to date cannot be before the from date.");
            if (t.DayNumber - f.DayNumber >= MaxSummaryDays) throw new DomainException("The date range can cover at most 10 years.");
            return (f, t);
        }

        var y = year ?? Today.Year;
        if (y is < 2000 or > 2100) throw new DomainException("Year must be between 2000 and 2100.");
        if (month is null)
            return year is null
                ? MonthRange(y, Today.Month)
                : (new DateOnly(y, 1, 1), new DateOnly(y, 12, 31));
        if (month is < 1 or > 12) throw new DomainException("Month must be between 1 and 12.");
        return MonthRange(y, month.Value);
    }

    private static (DateOnly, DateOnly) MonthRange(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    private async Task<LeaveRequestDto> ReviewAsync(LeaveActor actor, Guid id, Func<LeaveRequest, Task> review, CancellationToken ct)
    {
        var request = await Find(id, ct);
        if (request.EmployeeId == actor.EmployeeId)
            throw new ForbiddenException("You cannot review your own leave request.");
        if (!actor.IsAdmin && !await IsManagerOfAsync(actor, request.EmployeeId, ct))
            throw new ForbiddenException("Only the employee's manager or an administrator can review this leave request.");
        await review(request);
        await requests.SaveChangesAsync(ct);
        return ToDto(request);
    }

    /// <summary>No overlap with the employee's other Pending/Approved requests, and enough balance.</summary>
    private async Task EnsureAllowedAsync(LeaveRequest request, Guid? exceptId, CancellationToken ct)
    {
        if (await requests.HasActiveOverlapAsync(request.EmployeeId, request.StartDate, request.EndDate, exceptId, ct))
            throw new DomainException("These dates overlap another pending or approved leave request.");

        var available = (await balances.GetAsync(request.EmployeeId, ct))?.Available ?? 0;
        var pending = await requests.PendingDaysAsync(request.EmployeeId, exceptId, ct);
        var requestable = available - pending;
        if (request.Days > requestable)
        {
            var why = pending > 0
                ? $"{Fmt(available)} available minus {pending} in other pending requests"
                : $"{Fmt(available)} available";
            throw new DomainException(
                $"Not enough leave balance: you can request up to {Fmt(Math.Max(requestable, 0))} days ({why}), " +
                $"but these dates contain {request.Days} working days.");
        }
    }

    private static string Fmt(decimal days) => days.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private async Task<bool> IsManagerOfAsync(LeaveActor actor, Guid employeeId, CancellationToken ct)
    {
        if (actor.EmployeeId is not { } managerId) return false;
        var employee = await employees.GetAsync(employeeId, ct);
        return employee?.ManagerId == managerId;
    }

    private async Task<LeaveRequest> Find(Guid id, CancellationToken ct) =>
        await requests.GetAsync(id, ct) ?? throw new NotFoundException("Leave request", id);

    private async Task<LeaveRequest> FindOwn(LeaveActor actor, Guid id, CancellationToken ct)
    {
        var employeeId = RequireEmployee(actor);
        var request = await Find(id, ct);
        if (request.EmployeeId != employeeId)
            throw new ForbiddenException("You can only change your own leave requests.");
        return request;
    }

    private static Guid RequireEmployee(LeaveActor actor) =>
        actor.EmployeeId ?? throw new DomainException(
            "Your login is not linked to an employee, so it has no leave requests or balance. Ask an administrator to link it.");

    private static LeaveType ParseType(string? value) =>
        Enum.TryParse<LeaveType>(value?.Trim(), ignoreCase: true, out var type) && Enum.IsDefined(type)
            && !int.TryParse(value, out _)
            ? type
            : throw new DomainException("Choose a leave type: Casual, Sick or Earned.");

    public static LeaveRequestDto ToDto(LeaveRequest r, string? employeeName = null) => new(
        r.Id, r.EmployeeId, employeeName, r.LeaveType.ToString(), r.StartDate, r.EndDate, r.Days, r.Reason,
        r.Status.ToString(), r.ReviewedBy, r.ReviewedAt, r.ReviewComment, r.CreatedAt, r.UpdatedAt);
}
