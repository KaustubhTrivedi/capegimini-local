using Alms.SharedKernel;

namespace Alms.Leaves.Domain.Entities;

/// <summary>Days of leave an employee can still take. Grows with monthly credits, shrinks on approval.</summary>
public sealed class LeaveBalance : Entity
{
    // Required by EF Core.
    private LeaveBalance() { }

    public Guid EmployeeId { get; private set; }
    public decimal Available { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static LeaveBalance Open(Guid employeeId, DateTime now)
    {
        if (employeeId == Guid.Empty) throw new DomainException("An employee is required.");
        return new LeaveBalance { EmployeeId = employeeId, Available = 0, UpdatedAt = now };
    }

    public void Credit(decimal days, DateTime now)
    {
        if (days <= 0) throw new DomainException("A credit must be more than zero days.");
        Available += days;
        UpdatedAt = now;
    }

    public void Deduct(int days, DateTime now)
    {
        if (days <= 0) throw new DomainException("A deduction must be more than zero days.");
        if (days > Available)
            throw new DomainException($"The employee has {Available:0.##} days of leave available, fewer than the {days} requested.");
        Available -= days;
        UpdatedAt = now;
    }
}
