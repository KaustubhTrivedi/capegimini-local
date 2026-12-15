using Alms.SharedKernel;

namespace Alms.Attendance.Domain.Entities;

public sealed class AttendanceEntry : Entity
{
    // Required by EF Core.
    private AttendanceEntry() { }

    public Guid EmployeeId { get; private set; }
    public string ProjectCode { get; private set; } = null!;
    public DateOnly Date { get; private set; }
    public decimal Hours { get; private set; }
    public string Status { get; private set; } = null!;

    public static AttendanceEntry Create(Guid employeeId, string projectCode, DateOnly date, decimal hours)
    {
        if (string.IsNullOrWhiteSpace(projectCode)) throw new DomainException("ProjectCode is required.");
        if (hours <= 0 || hours > 24) throw new DomainException("Hours must be between 0 and 24.");

        return new AttendanceEntry
        {
            EmployeeId = employeeId,
            ProjectCode = projectCode.Trim(),
            Date = date,
            Hours = hours,
            Status = "Pending",
        };
    }
}
