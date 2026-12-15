using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Application.Options;
using Alms.Leaves.Application.Services;
using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Tests;

/// <summary>In-memory stand-in for both repositories (they share one unit of work in production).</summary>
public sealed class FakeLeaveStore : ILeaveRequestRepository, ILeaveBalanceRepository
{
    public List<LeaveRequest> Requests { get; } = [];
    public List<LeaveBalance> Balances { get; } = [];
    public List<LeaveCredit> Credits { get; } = [];
    private readonly List<LeaveCredit> stagedCredits = [];
    private readonly List<LeaveBalance> stagedBalances = [];
    public int Saves { get; private set; }

    /// <summary>Results to return from the next TrySaveCreditAsync calls (simulates another instance winning).</summary>
    public Queue<CreditSaveResult> NextCreditSaves { get; } = new();

    /// <summary>Runs when a credit save fails, e.g. to commit the other instance's credit.</summary>
    public Action? OnCreditSaveFailed { get; set; }

    public Task<LeaveRequest?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Requests.FirstOrDefault(r => r.Id == id));

    public Task<IReadOnlyList<LeaveRequest>> ListByEmployeeAsync(Guid employeeId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LeaveRequest>>(Requests.Where(r => r.EmployeeId == employeeId).ToList());

    public Task<IReadOnlyList<LeaveRequest>> ListPendingAsync(IReadOnlyCollection<Guid>? employeeIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LeaveRequest>>(Requests
            .Where(r => r.Status == LeaveStatus.Pending && (employeeIds is null || employeeIds.Contains(r.EmployeeId))).ToList());

    public Task<bool> HasActiveOverlapAsync(Guid employeeId, DateOnly from, DateOnly to, Guid? exceptId, CancellationToken ct) =>
        Task.FromResult(Requests.Any(r => r.EmployeeId == employeeId && r.IsActive && r.Overlaps(from, to) && r.Id != exceptId));

    public Task<int> PendingDaysAsync(Guid employeeId, Guid? exceptId, CancellationToken ct) =>
        Task.FromResult(Requests.Where(r => r.EmployeeId == employeeId && r.Status == LeaveStatus.Pending && r.Id != exceptId).Sum(r => r.Days));

    public Task<IReadOnlyList<LeaveRequest>> ListApprovedOverlappingAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LeaveRequest>>(Requests
            .Where(r => r.EmployeeId == employeeId && r.Status == LeaveStatus.Approved && r.Overlaps(from, to)).ToList());

    public void Add(LeaveRequest request) => Requests.Add(request);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        Saves++;
        return Task.CompletedTask;
    }

    Task<LeaveBalance?> ILeaveBalanceRepository.GetAsync(Guid employeeId, CancellationToken ct) =>
        Task.FromResult(Balances.FirstOrDefault(b => b.EmployeeId == employeeId));

    public void Add(LeaveBalance balance) => stagedBalances.Add(balance);

    public Task<bool> HasCreditAsync(Guid employeeId, int year, int month, CancellationToken ct) =>
        Task.FromResult(Credits.Any(c => c.EmployeeId == employeeId && c.Year == year && c.Month == month));

    public Task<decimal> CreditedDaysAsync(Guid employeeId, int year, CancellationToken ct) =>
        Task.FromResult(Credits.Where(c => c.EmployeeId == employeeId && c.Year == year).Sum(c => c.Days));

    public void AddCredit(LeaveCredit credit) => stagedCredits.Add(credit);

    public Task<CreditSaveResult> TrySaveCreditAsync(CancellationToken ct)
    {
        var result = NextCreditSaves.TryDequeue(out var forced) ? forced : CreditSaveResult.Saved;
        // The unique index on (EmployeeId, Year, Month).
        if (stagedCredits.Any(s => Credits.Any(c => c.EmployeeId == s.EmployeeId && c.Year == s.Year && c.Month == s.Month)))
            result = CreditSaveResult.Duplicate;
        if (result == CreditSaveResult.Saved)
        {
            Credits.AddRange(stagedCredits);
            Balances.AddRange(stagedBalances);
        }
        else
        {
            OnCreditSaveFailed?.Invoke();
        }
        stagedCredits.Clear();
        stagedBalances.Clear();
        return Task.FromResult(result);
    }

    /// <summary>Gives an employee a balance as if credited earlier.</summary>
    public LeaveBalance GiveBalance(Guid employeeId, decimal days)
    {
        var balance = LeaveBalance.Open(employeeId, DateTime.UtcNow);
        if (days > 0) balance.Credit(days, DateTime.UtcNow);
        Balances.Add(balance);
        return balance;
    }

    public decimal AvailableOf(Guid employeeId) => Balances.Single(b => b.EmployeeId == employeeId).Available;
}

public sealed class FakeEmployeesClient : IEmployeesClient
{
    public List<EmployeeDto> Employees { get; } = [];
    public int ListCalls { get; private set; }

    public EmployeeDto AddEmployee(string code, string grade = "G1", Guid? managerId = null)
    {
        var employee = new EmployeeDto(Guid.CreateVersion7(), code, "First" + code, "Last" + code, code + "@example.org", grade, managerId);
        Employees.Add(employee);
        return employee;
    }

    public Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct)
    {
        ListCalls++;
        return Task.FromResult<IReadOnlyList<EmployeeDto>>(Employees.ToList());
    }

    public Task<EmployeeDto?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<EmployeeDto>> ListReportsAsync(Guid managerId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EmployeeDto>>(Employees.Where(e => e.ManagerId == managerId).ToList());
}

public sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>A manager with two reports and an unrelated employee, plus the services under test.</summary>
public sealed class LeavesFixture
{
    /// <summary>Monday 2026-12-07.</summary>
    public static readonly DateTimeOffset Start = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    public FakeLeaveStore Store { get; } = new();
    public FakeEmployeesClient People { get; } = new();
    public ManualTimeProvider Time { get; } = new(Start);
    public LeaveCreditOptions Options { get; } = new()
    {
        MonthlyCredit = new(StringComparer.OrdinalIgnoreCase) { ["G1"] = 1.0m, ["G2"] = 1.25m, ["G3"] = 1.5m, ["G4"] = 1.75m, ["G5"] = 2.0m },
    };

    public EmployeeDto Manager { get; }
    public EmployeeDto Alice { get; }
    public EmployeeDto Bob { get; }
    public EmployeeDto Outsider { get; }

    public LeavesFixture()
    {
        Manager = People.AddEmployee("M1", "G4");
        Alice = People.AddEmployee("A1", "G2", Manager.Id);
        Bob = People.AddEmployee("B1", "G1", Manager.Id);
        Outsider = People.AddEmployee("O1", "G3");
    }

    public LeaveRequestService Leaves => new(Store, Store, People, Time);
    public LeaveCreditService Credits => new(People, Store, Options, Time);

    public static LeaveActor As(EmployeeDto employee) => new(employee.Id, employee.EmployeeCode.ToLowerInvariant(), false);
    public static readonly LeaveActor Admin = new(null, "admin", true);

    public static SaveLeaveRequestRequest Body(string start, string end, string type = "Casual", string? reason = "Trip") =>
        new(type, DateOnly.Parse(start), DateOnly.Parse(end), reason);
}
