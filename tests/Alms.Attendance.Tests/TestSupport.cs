using System.Linq.Expressions;
using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Interfaces;
using Alms.Attendance.Application.Services;
using Alms.Attendance.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Attendance.Tests;

/// <summary>A list-backed repository with the same contract as EfRepository.</summary>
public sealed class InMemoryRepository<T> : IRepository<T> where T : Entity
{
    public List<T> Items { get; } = [];
    public int Saves { get; private set; }

    public Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<T>>(Items.ToList());
    public Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<T>>(Items.Where(predicate.Compile()).ToList());
    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));
    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.Any(x => x.Id == id));
    public void Remove(T entity) => Items.Remove(entity);
    public Task<T?> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(predicate.Compile()));
    public Task AddAsync(T entity, CancellationToken ct = default) { Items.Add(entity); return Task.CompletedTask; }
    public Task SaveChangesAsync(CancellationToken ct = default) { Saves++; return Task.CompletedTask; }
}

public sealed class FakeProjectsClient : IProjectsClient
{
    public Dictionary<Guid, List<string>> Codes { get; } = [];
    public Exception? Failure { get; set; }

    public void Assign(Guid employeeId, string code)
    {
        if (!Codes.TryGetValue(employeeId, out var list)) Codes[employeeId] = list = [];
        list.Add(code);
    }

    public Task<IReadOnlyList<ProjectAssignmentDto>> GetAssignmentsAsync(Guid employeeId, CancellationToken ct)
    {
        if (Failure is not null) throw Failure;
        var rows = Codes.GetValueOrDefault(employeeId, [])
            .Select(c => new ProjectAssignmentDto(Guid.NewGuid(), c, c + " project", employeeId)).ToList();
        return Task.FromResult<IReadOnlyList<ProjectAssignmentDto>>(rows);
    }
}

public sealed class FakeLeavesClient : ILeavesClient
{
    public HashSet<(Guid, DateOnly)> Leaves { get; } = [];
    public Exception? Failure { get; set; }
    public int Calls { get; private set; }

    public Task<bool> HasLeaveAsync(Guid employeeId, DateOnly date, CancellationToken ct)
    {
        Calls++;
        if (Failure is not null) throw Failure;
        return Task.FromResult(Leaves.Contains((employeeId, date)));
    }
}

public sealed class FakeEmployeesClient : IEmployeesClient
{
    public Dictionary<Guid, Guid> ManagerOf { get; } = [];

    public Task<IReadOnlyList<EmployeeSummaryDto>> GetReportsAsync(Guid managerId, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<EmployeeSummaryDto>>(ManagerOf.Where(p => p.Value == managerId)
            .Select(p => Summary(p.Key)).ToList());

    public Task<EmployeeSummaryDto?> GetAsync(Guid id, CancellationToken ct)
        => Task.FromResult<EmployeeSummaryDto?>(Summary(id));

    private EmployeeSummaryDto Summary(Guid id)
        => new(id, "E" + id.ToString()[..4], "First", "Last", ManagerOf.TryGetValue(id, out var m) ? m : null);
}

public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>An AttendanceService wired to fakes, with a manager, two reports and an admin.</summary>
public sealed class Fixture
{
    public static readonly DateOnly Today = new(2026, 12, 15); // A Tuesday.

    public InMemoryRepository<AttendanceEntry> Repository { get; } = new();
    public FakeProjectsClient Projects { get; } = new();
    public FakeLeavesClient Leaves { get; } = new();
    public FakeEmployeesClient Employees { get; } = new();
    public FixedClock Clock { get; } = new(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero));

    public Guid ManagerId { get; } = Guid.NewGuid();
    public Guid AliceId { get; } = Guid.NewGuid();
    public Guid BobId { get; } = Guid.NewGuid();
    public Guid OutsiderId { get; } = Guid.NewGuid();

    public Caller Manager => new(Guid.NewGuid(), ManagerId, false);
    public Caller Alice => new(Guid.NewGuid(), AliceId, false);
    public Caller Bob => new(Guid.NewGuid(), BobId, false);
    public Caller Outsider => new(Guid.NewGuid(), OutsiderId, false);
    public Caller Admin { get; } = new(Guid.NewGuid(), null, true);

    public AttendanceService Service { get; }

    public Fixture()
    {
        Employees.ManagerOf[AliceId] = ManagerId;
        Employees.ManagerOf[BobId] = ManagerId;
        Projects.Assign(AliceId, "ALPHA");
        Projects.Assign(BobId, "ALPHA");
        Service = new AttendanceService(Repository, new AutoApprovalPolicy(Projects, Leaves), Employees, Clock);
    }
}
