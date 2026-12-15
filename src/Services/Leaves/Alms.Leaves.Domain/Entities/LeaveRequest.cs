using Alms.SharedKernel;

namespace Alms.Leaves.Domain.Entities;

/// <summary>
/// A request for leave from <see cref="StartDate"/> to <see cref="EndDate"/> (both included).
/// <see cref="Days"/> counts the working days (Mon-Fri) in that range. Only a Pending request can be
/// changed, cancelled, approved or rejected; approved, rejected and cancelled requests are final.
/// </summary>
public sealed class LeaveRequest : Entity
{
    public const int ReasonMaxLength = 500;
    public const int CommentMaxLength = 500;
    public const int ReviewerMaxLength = 100;

    // Required by EF Core.
    private LeaveRequest() { }

    public Guid EmployeeId { get; private set; }
    public LeaveType LeaveType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public int Days { get; private set; }
    public string Reason { get; private set; } = "";
    public LeaveStatus Status { get; private set; }
    /// <summary>User name of the manager or admin who approved or rejected the request.</summary>
    public string? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewComment { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public bool IsActive => Status is LeaveStatus.Pending or LeaveStatus.Approved;

    public static LeaveRequest Create(Guid employeeId, LeaveType leaveType, DateOnly startDate, DateOnly endDate,
        string? reason, DateTime now)
    {
        if (employeeId == Guid.Empty) throw new DomainException("An employee is required.");
        var request = new LeaveRequest
        {
            EmployeeId = employeeId,
            Status = LeaveStatus.Pending,
            CreatedAt = now,
        };
        request.SetDetails(leaveType, startDate, endDate, reason, now);
        return request;
    }

    public void Update(LeaveType leaveType, DateOnly startDate, DateOnly endDate, string? reason, DateTime now)
    {
        EnsurePending("changed");
        SetDetails(leaveType, startDate, endDate, reason, now);
    }

    public void Cancel(DateTime now)
    {
        EnsurePending("cancelled");
        Status = LeaveStatus.Cancelled;
        UpdatedAt = now;
    }

    public void Approve(string reviewer, string? comment, DateTime now) =>
        Review(LeaveStatus.Approved, reviewer, comment, now);

    public void Reject(string reviewer, string? comment, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(comment)) throw new DomainException("Give a reason for rejecting the leave request.");
        Review(LeaveStatus.Rejected, reviewer, comment, now);
    }

    /// <summary>True when the range overlaps <paramref name="from"/>..<paramref name="to"/> (both included).</summary>
    public bool Overlaps(DateOnly from, DateOnly to) => StartDate <= to && EndDate >= from;

    private void Review(LeaveStatus status, string reviewer, string? comment, DateTime now)
    {
        EnsurePending(status == LeaveStatus.Approved ? "approved" : "rejected");
        if (string.IsNullOrWhiteSpace(reviewer)) throw new DomainException("A reviewer is required.");
        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment?.Length > CommentMaxLength)
            throw new DomainException($"The comment can have at most {CommentMaxLength} characters.");
        Status = status;
        ReviewedBy = reviewer.Length > ReviewerMaxLength ? reviewer[..ReviewerMaxLength] : reviewer;
        ReviewedAt = now;
        ReviewComment = comment;
        UpdatedAt = now;
    }

    private void SetDetails(LeaveType leaveType, DateOnly startDate, DateOnly endDate, string? reason, DateTime now)
    {
        if (!Enum.IsDefined(leaveType)) throw new DomainException("Choose a leave type: Casual, Sick or Earned.");
        if (startDate == default || endDate == default) throw new DomainException("Start date and end date are required.");
        if (endDate < startDate) throw new DomainException("The end date cannot be before the start date.");
        var days = WorkingDays.Count(startDate, endDate);
        if (days == 0) throw new DomainException("The selected dates contain no working days (Monday to Friday).");
        reason = reason?.Trim() ?? "";
        if (reason.Length > ReasonMaxLength)
            throw new DomainException($"The reason can have at most {ReasonMaxLength} characters.");

        LeaveType = leaveType;
        StartDate = startDate;
        EndDate = endDate;
        Days = days;
        Reason = reason;
        UpdatedAt = now;
    }

    private void EnsurePending(string action)
    {
        if (Status != LeaveStatus.Pending)
            throw new DomainException($"Only a pending leave request can be {action}. This one is {Status.ToString().ToLowerInvariant()}.");
    }
}
