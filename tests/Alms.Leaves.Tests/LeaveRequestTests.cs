using Alms.Leaves.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Leaves.Tests;

public sealed class LeaveRequestTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    private static LeaveRequest Create(string start = "2026-12-14", string end = "2026-12-16") =>
        LeaveRequest.Create(Guid.CreateVersion7(), LeaveType.Casual, DateOnly.Parse(start), DateOnly.Parse(end), " Trip ", Now);

    [Fact]
    public void Create_counts_working_days_and_starts_pending()
    {
        var request = Create("2026-12-11", "2026-12-14");
        Assert.Equal(2, request.Days);
        Assert.Equal(LeaveStatus.Pending, request.Status);
        Assert.Equal("Trip", request.Reason);
    }

    [Theory]
    [InlineData("2026-12-16", "2026-12-14")]
    [InlineData("2026-12-12", "2026-12-13")]
    public void Create_rejects_bad_ranges(string start, string end) =>
        Assert.Throws<DomainException>(() => Create(start, end));

    [Fact]
    public void Only_pending_requests_change()
    {
        var request = Create();
        request.Approve("boss", null, Now);
        Assert.Throws<DomainException>(() => request.Update(LeaveType.Sick, new(2026, 12, 14), new(2026, 12, 14), null, Now));
        Assert.Throws<DomainException>(() => request.Cancel(Now));
        Assert.Throws<DomainException>(() => request.Reject("boss", "no", Now));
    }

    [Fact]
    public void Reject_needs_a_comment()
    {
        var request = Create();
        Assert.Throws<DomainException>(() => request.Reject("boss", " ", Now));
        request.Reject("boss", "Busy week", Now);
        Assert.Equal(LeaveStatus.Rejected, request.Status);
        Assert.Equal("Busy week", request.ReviewComment);
        Assert.Equal("boss", request.ReviewedBy);
    }

    [Fact]
    public void Balance_cannot_go_negative()
    {
        var balance = LeaveBalance.Open(Guid.CreateVersion7(), Now);
        balance.Credit(1.5m, Now);
        Assert.Throws<DomainException>(() => balance.Deduct(2, Now));
        balance.Deduct(1, Now);
        Assert.Equal(0.5m, balance.Available);
    }
}
