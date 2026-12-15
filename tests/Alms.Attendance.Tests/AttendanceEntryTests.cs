using Alms.Attendance.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Attendance.Tests;

public sealed class AttendanceEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2026, 12, 15);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(24.5)]
    [InlineData(1.005)]
    public void Create_rejects_invalid_hours(double hours)
        => Assert.Throws<DomainException>(() => AttendanceEntry.Create(Guid.NewGuid(), "ALPHA", Day, (decimal)hours, false, Now));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("THIS-CODE-IS-TOO-LONG-1")]
    public void Create_rejects_invalid_project_codes(string code)
        => Assert.Throws<DomainException>(() => AttendanceEntry.Create(Guid.NewGuid(), code, Day, 8, false, Now));

    [Fact]
    public void Create_sets_status_from_the_auto_approval_result()
    {
        var approved = AttendanceEntry.Create(Guid.NewGuid(), " ALPHA ", Day, 24, true, Now);
        var pending = AttendanceEntry.Create(Guid.NewGuid(), "ALPHA", Day, 0.25m, false, Now);

        Assert.Equal(AttendanceStatus.Approved, approved.Status);
        Assert.True(approved.IsAutoApproved);
        Assert.Equal("ALPHA", approved.ProjectCode);
        Assert.Equal(AttendanceStatus.Pending, pending.Status);
        Assert.Equal(Now, pending.CreatedAt);
    }

    [Fact]
    public void Approve_and_reject_record_the_reviewer_and_only_apply_to_pending_entries()
    {
        var reviewer = Guid.NewGuid();
        var entry = AttendanceEntry.Create(Guid.NewGuid(), "ALPHA", Day, 8, false, Now);

        entry.Approve(reviewer, "  ok  ", Now.AddHours(1));

        Assert.Equal(AttendanceStatus.Approved, entry.Status);
        Assert.False(entry.IsAutoApproved);
        Assert.Equal(reviewer, entry.ReviewedBy);
        Assert.Equal("ok", entry.ReviewComment);
        Assert.Throws<DomainException>(() => entry.Reject(reviewer, "too late", Now));
    }

    [Fact]
    public void Reject_requires_a_comment()
    {
        var entry = AttendanceEntry.Create(Guid.NewGuid(), "ALPHA", Day, 8, false, Now);
        Assert.Throws<DomainException>(() => entry.Reject(Guid.NewGuid(), " ", Now));
        entry.Reject(Guid.NewGuid(), "Wrong project", Now);
        Assert.Equal(AttendanceStatus.Rejected, entry.Status);
    }

    [Fact]
    public void Employees_cannot_review_their_own_entries()
    {
        var employee = Guid.NewGuid();
        var entry = AttendanceEntry.Create(employee, "ALPHA", Day, 8, false, Now);
        Assert.Throws<DomainException>(() => entry.Approve(employee, null, Now));
    }

    [Fact]
    public void Update_clears_an_earlier_review_and_re_evaluates()
    {
        var entry = AttendanceEntry.Create(Guid.NewGuid(), "ALPHA", Day, 8, false, Now);
        entry.Reject(Guid.NewGuid(), "Wrong project", Now);

        entry.Update("BETA", Day.AddDays(-1), 6, false, Now.AddHours(2));

        Assert.Equal(AttendanceStatus.Pending, entry.Status);
        Assert.Null(entry.ReviewedBy);
        Assert.Null(entry.ReviewedAt);
        Assert.Null(entry.ReviewComment);
        Assert.Equal(Now.AddHours(2), entry.UpdatedAt);

        entry.Update("BETA", Day, 6, true, Now.AddHours(3));
        Assert.True(entry.IsAutoApproved);
    }
}
