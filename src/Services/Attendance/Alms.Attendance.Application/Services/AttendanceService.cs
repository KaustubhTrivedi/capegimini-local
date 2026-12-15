using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Exceptions;
using Alms.Attendance.Application.Interfaces;
using Alms.Attendance.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Attendance.Application.Services;

public sealed class AttendanceService(
    IRepository<AttendanceEntry> repository,
    IAutoApprovalPolicy autoApproval,
    IEmployeesClient employees,
    TimeProvider clock) : IAttendanceService
{
    private const int MaxRangeDays = 366;

    public async Task<IReadOnlyList<AttendanceEntryDto>> ListMineAsync(Caller caller, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var employeeId = RequireEmployee(caller);
        var today = Today();
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? start.AddMonths(1).AddDays(-1);
        if (end < start) throw new DomainException("'from' must be on or before 'to'.");
        if (end.DayNumber - start.DayNumber >= MaxRangeDays)
            throw new DomainException($"Choose a range of at most {MaxRangeDays} days.");

        var items = await repository.ListAsync(x => x.EmployeeId == employeeId && x.Date >= start && x.Date <= end, ct);
        return Sort(items).Select(ToDto).ToList();
    }

    public async Task<AttendanceEntryDto> GetAsync(Caller caller, Guid id, CancellationToken ct)
    {
        var entry = await Find(id, ct);
        if (entry.EmployeeId != caller.EmployeeId && !caller.IsAdmin && !await IsReportAsync(caller, entry.EmployeeId, ct))
            throw new ForbiddenException("You can only view your own attendance or your reports' attendance.");
        return ToDto(entry);
    }

    public async Task<AttendanceEntryDto> CreateAsync(Caller caller, SaveAttendanceEntryRequest request, CancellationToken ct)
    {
        var employeeId = RequireEmployee(caller);
        var code = AttendanceEntry.NormalizeProjectCode(request.ProjectCode);
        await EnsureFitsAsync(employeeId, null, code, request.Date, request.Hours, ct);

        var approve = await autoApproval.CanAutoApproveAsync(employeeId, code, request.Date, ct);
        var entry = AttendanceEntry.Create(employeeId, code, request.Date, request.Hours, approve, clock.GetUtcNow());
        await repository.AddAsync(entry, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    public async Task<AttendanceEntryDto> UpdateAsync(Caller caller, Guid id, SaveAttendanceEntryRequest request, CancellationToken ct)
    {
        var entry = await FindOwn(caller, id, ct);
        var code = AttendanceEntry.NormalizeProjectCode(request.ProjectCode);
        await EnsureFitsAsync(entry.EmployeeId, entry.Id, code, request.Date, request.Hours, ct);

        var approve = await autoApproval.CanAutoApproveAsync(entry.EmployeeId, code, request.Date, ct);
        entry.Update(code, request.Date, request.Hours, approve, clock.GetUtcNow());
        await repository.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    public async Task DeleteAsync(Caller caller, Guid id, CancellationToken ct)
    {
        var entry = await FindOwn(caller, id, ct);
        repository.Remove(entry);
        await repository.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AttendanceEntryDto>> ListPendingAsync(Caller caller, CancellationToken ct)
    {
        IReadOnlyList<AttendanceEntry> items;
        if (caller.IsAdmin)
        {
            items = await repository.ListAsync(x => x.Status == AttendanceStatus.Pending, ct);
        }
        else
        {
            var reports = await ReportIdsAsync(caller, ct);
            if (reports.Count == 0) return [];
            items = await repository.ListAsync(x => x.Status == AttendanceStatus.Pending && reports.Contains(x.EmployeeId), ct);
        }
        return items.OrderBy(x => x.Date).ThenBy(x => x.CreatedAt).Select(ToDto).ToList();
    }

    public Task<AttendanceEntryDto> ApproveAsync(Caller caller, Guid id, ReviewAttendanceRequest request, CancellationToken ct)
        => ReviewAsync(caller, id, entry => entry.Approve(caller.ReviewerId, request.Comment, clock.GetUtcNow()), ct);

    public Task<AttendanceEntryDto> RejectAsync(Caller caller, Guid id, ReviewAttendanceRequest request, CancellationToken ct)
        => ReviewAsync(caller, id, entry => entry.Reject(caller.ReviewerId, request.Comment, clock.GetUtcNow()), ct);

    public async Task<ProjectAttendanceDto> GetProjectAttendanceAsync(
        Caller caller, string projectCode, string? period, DateOnly? date, CancellationToken ct)
    {
        var code = AttendanceEntry.NormalizeProjectCode(projectCode);
        var (name, from, to) = Range(period, date ?? Today());

        IReadOnlyList<AttendanceEntry> items;
        if (caller.IsAdmin)
        {
            items = await repository.ListAsync(x => x.ProjectCode == code && x.Date >= from && x.Date <= to, ct);
        }
        else
        {
            var reports = await ReportIdsAsync(caller, ct);
            if (reports.Count == 0)
                throw new ForbiddenException("Only managers and administrators can view project attendance.");
            items = await repository.ListAsync(
                x => x.ProjectCode == code && x.Date >= from && x.Date <= to && reports.Contains(x.EmployeeId), ct);
        }

        var counted = items.Where(x => x.Status != AttendanceStatus.Rejected).ToList();
        var totals = items
            .GroupBy(x => x.EmployeeId)
            .Select(g => new EmployeeHoursDto(
                g.Key,
                g.Where(x => x.Status != AttendanceStatus.Rejected).Sum(x => x.Hours),
                g.Where(x => x.Status == AttendanceStatus.Approved).Sum(x => x.Hours)))
            .OrderByDescending(t => t.TotalHours)
            .ToList();

        return new ProjectAttendanceDto(
            code, name, from, to,
            Sort(items).Select(ToDto).ToList(),
            totals,
            counted.Sum(x => x.Hours),
            counted.Where(x => x.Status == AttendanceStatus.Approved).Sum(x => x.Hours));
    }

    /// <summary>Day, ISO week (Monday to Sunday) or calendar month containing <paramref name="date"/>.</summary>
    public static (string Period, DateOnly From, DateOnly To) Range(string? period, DateOnly date)
    {
        switch (period?.Trim().ToLowerInvariant())
        {
            case null or "" or "day":
                return ("day", date, date);
            case "week":
                var monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
                return ("week", monday, monday.AddDays(6));
            case "month":
                var first = new DateOnly(date.Year, date.Month, 1);
                return ("month", first, first.AddMonths(1).AddDays(-1));
            default:
                throw new DomainException("Period must be day, week or month.");
        }
    }

    private async Task<AttendanceEntryDto> ReviewAsync(Caller caller, Guid id, Action<AttendanceEntry> review, CancellationToken ct)
    {
        var entry = await Find(id, ct);
        if (entry.EmployeeId == caller.EmployeeId)
            throw new ForbiddenException("You cannot approve or reject your own attendance.");
        if (!caller.IsAdmin && !await IsReportAsync(caller, entry.EmployeeId, ct))
            throw new ForbiddenException("Only the employee's manager or an administrator can review this attendance.");

        review(entry);
        await repository.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    /// <summary>Unique (employee, project code, date) and at most 24 hours per employee per date.</summary>
    private async Task EnsureFitsAsync(Guid employeeId, Guid? exceptId, string code, DateOnly date, decimal hours, CancellationToken ct)
    {
        var sameDay = await repository.ListAsync(x => x.EmployeeId == employeeId && x.Date == date && x.Id != exceptId, ct);
        if (sameDay.Any(x => string.Equals(x.ProjectCode, code, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"You already have attendance for {code} on {date:yyyy-MM-dd}. Edit that entry instead.");
        var booked = sameDay.Sum(x => x.Hours);
        if (booked + hours > AttendanceEntry.MaxHoursPerDay)
            throw new DomainException(
                $"You already have {booked:0.##} hours on {date:yyyy-MM-dd}; a day cannot exceed {AttendanceEntry.MaxHoursPerDay:0} hours.");
    }

    private async Task<AttendanceEntry> Find(Guid id, CancellationToken ct)
        => await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Attendance entry", id);

    private async Task<AttendanceEntry> FindOwn(Caller caller, Guid id, CancellationToken ct)
    {
        var employeeId = RequireEmployee(caller);
        var entry = await Find(id, ct);
        if (entry.EmployeeId != employeeId)
            throw new ForbiddenException("You can only change your own attendance.");
        return entry;
    }

    private async Task<bool> IsReportAsync(Caller caller, Guid employeeId, CancellationToken ct)
        => (await ReportIdsAsync(caller, ct)).Contains(employeeId);

    private async Task<List<Guid>> ReportIdsAsync(Caller caller, CancellationToken ct)
    {
        if (caller.EmployeeId is not { } managerId) return [];
        var reports = await employees.GetReportsAsync(managerId, ct);
        return reports.Select(r => r.Id).ToList();
    }

    private static Guid RequireEmployee(Caller caller)
        => caller.EmployeeId ?? throw new DomainException(
            "Your login is not linked to an employee, so you have no attendance of your own. Ask an administrator to link it.");

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    private static IEnumerable<AttendanceEntry> Sort(IEnumerable<AttendanceEntry> items)
        => items.OrderBy(x => x.Date).ThenBy(x => x.ProjectCode, StringComparer.OrdinalIgnoreCase);

    public static AttendanceEntryDto ToDto(AttendanceEntry e) => new(
        e.Id, e.EmployeeId, e.ProjectCode, e.Date, e.Hours, e.Status.ToString(), e.IsAutoApproved,
        e.ReviewedBy, e.ReviewedAt, e.ReviewComment, e.CreatedAt, e.UpdatedAt);
}
