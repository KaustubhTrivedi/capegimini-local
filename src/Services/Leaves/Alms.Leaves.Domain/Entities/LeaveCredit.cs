using Alms.SharedKernel;

namespace Alms.Leaves.Domain.Entities;

/// <summary>
/// Ledger row for one monthly credit. (EmployeeId, Year, Month) is unique, so an employee is credited
/// at most once per month even when the credit job runs again or on two instances.
/// </summary>
public sealed class LeaveCredit : Entity
{
    // Required by EF Core.
    private LeaveCredit() { }

    public Guid EmployeeId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string Grade { get; private set; } = null!;
    public decimal Days { get; private set; }
    public DateTime CreditedAt { get; private set; }

    public static LeaveCredit Create(Guid employeeId, int year, int month, string grade, decimal days, DateTime now)
    {
        if (employeeId == Guid.Empty) throw new DomainException("An employee is required.");
        if (year is < 2000 or > 2100) throw new DomainException("Year must be between 2000 and 2100.");
        if (month is < 1 or > 12) throw new DomainException("Month must be between 1 and 12.");
        if (days <= 0) throw new DomainException("A credit must be more than zero days.");
        return new LeaveCredit
        {
            EmployeeId = employeeId, Year = year, Month = month, Grade = grade.Trim(), Days = days, CreditedAt = now,
        };
    }
}
