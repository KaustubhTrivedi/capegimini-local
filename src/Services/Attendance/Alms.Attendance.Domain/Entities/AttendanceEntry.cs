using Alms.SharedKernel;

namespace Alms.Attendance.Domain.Entities;

/// <summary>Hours one employee worked on one project code on one date.</summary>
public sealed class AttendanceEntry : Entity
{
    public const int ProjectCodeMaxLength = 20;
    public const int CommentMaxLength = 500;
    public const decimal MaxHoursPerDay = 24m;

    // Required by EF Core.
    private AttendanceEntry() { }

    public Guid EmployeeId { get; private set; }
    public string ProjectCode { get; private set; } = null!;
    public DateOnly Date { get; private set; }
    public decimal Hours { get; private set; }
    public AttendanceStatus Status { get; private set; }

    /// <summary>The employee who approved or rejected the entry. Null while pending and for auto-approved entries.</summary>
    public Guid? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewComment { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    /// <summary>True when the entry was approved by the auto-approval rule rather than by a reviewer.</summary>
    public bool IsAutoApproved => Status == AttendanceStatus.Approved && ReviewedBy is null;

    /// <param name="autoApprove">Result of the auto-approval rule: Approved when true, Pending otherwise.</param>
    public static AttendanceEntry Create(
        Guid employeeId, string projectCode, DateOnly date, decimal hours, bool autoApprove, DateTimeOffset now)
    {
        if (employeeId == Guid.Empty) throw new DomainException("EmployeeId is required.");

        var entry = new AttendanceEntry { EmployeeId = employeeId, CreatedAt = now };
        entry.Apply(projectCode, date, hours, autoApprove);
        return entry;
    }

    /// <summary>
    /// Changes the project code, date or hours. The entry goes back through the approval rule: any
    /// earlier review (approval or rejection) is cleared.
    /// </summary>
    public void Update(string projectCode, DateOnly date, decimal hours, bool autoApprove, DateTimeOffset now)
    {
        Apply(projectCode, date, hours, autoApprove);
        UpdatedAt = now;
    }

    public void Approve(Guid reviewerId, string? comment, DateTimeOffset now)
    {
        Review(reviewerId, comment, now);
        Status = AttendanceStatus.Approved;
    }

    public void Reject(Guid reviewerId, string? comment, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(comment)) throw new DomainException("Give a reason for the rejection.");
        Review(reviewerId, comment, now);
        Status = AttendanceStatus.Rejected;
    }

    public static string NormalizeProjectCode(string? projectCode)
    {
        if (string.IsNullOrWhiteSpace(projectCode)) throw new DomainException("Project code is required.");
        var code = projectCode.Trim();
        if (code.Length > ProjectCodeMaxLength)
            throw new DomainException($"Project code can be at most {ProjectCodeMaxLength} characters.");
        return code;
    }

    private void Apply(string projectCode, DateOnly date, decimal hours, bool autoApprove)
    {
        var code = NormalizeProjectCode(projectCode);
        if (date == default) throw new DomainException("Date is required.");
        if (hours <= 0 || hours > MaxHoursPerDay)
            throw new DomainException("Hours must be more than 0 and at most 24.");
        if (decimal.Round(hours, 2) != hours) throw new DomainException("Hours can have at most two decimal places.");

        ProjectCode = code;
        Date = date;
        Hours = hours;
        Status = autoApprove ? AttendanceStatus.Approved : AttendanceStatus.Pending;
        ReviewedBy = null;
        ReviewedAt = null;
        ReviewComment = null;
    }

    private void Review(Guid reviewerId, string? comment, DateTimeOffset now)
    {
        if (Status != AttendanceStatus.Pending) throw new DomainException("Only pending entries can be reviewed.");
        if (reviewerId == EmployeeId) throw new DomainException("You cannot review your own attendance.");
        var text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (text?.Length > CommentMaxLength)
            throw new DomainException($"Comment can be at most {CommentMaxLength} characters.");

        ReviewedBy = reviewerId;
        ReviewedAt = now;
        ReviewComment = text;
        UpdatedAt = now;
    }
}
