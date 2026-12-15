using Alms.SharedKernel;

namespace Alms.Leaves.Domain.Entities;

public sealed class LeaveRequest : Entity
{
    // Required by EF Core.
    private LeaveRequest() { }

    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Status { get; private set; } = null!;

    public static LeaveRequest Create(Guid employeeId, string leaveType, DateOnly startDate, DateOnly endDate)
    {
        if (string.IsNullOrWhiteSpace(leaveType)) throw new DomainException("LeaveType is required.");
        if (endDate < startDate) throw new DomainException("EndDate cannot be before StartDate.");

        return new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveType = leaveType.Trim(),
            StartDate = startDate,
            EndDate = endDate,
            Status = "Pending",
        };
    }
}
