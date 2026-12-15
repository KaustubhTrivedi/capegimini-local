using Alms.Leaves.Application;
using Alms.Leaves.Domain.Entities;
using Alms.SharedKernel;
using static Alms.Leaves.Tests.LeavesFixture;

namespace Alms.Leaves.Tests;

public sealed class LeaveRequestServiceTests
{
    private readonly LeavesFixture f = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Request_within_balance_is_pending()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        var created = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-18"), Ct);
        Assert.Equal("Pending", created.Status);
        Assert.Equal(5, created.Days);
        Assert.Equal(f.Alice.Id, created.EmployeeId);
        Assert.Equal(5, f.Store.AvailableOf(f.Alice.Id)); // nothing deducted until approval
    }

    [Fact]
    public async Task Request_over_balance_is_rejected_with_a_friendly_message()
    {
        f.Store.GiveBalance(f.Alice.Id, 2.5m);
        var error = await Assert.ThrowsAsync<DomainException>(() =>
            f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct));
        Assert.Contains("up to 2.5 days", error.Message);
        Assert.Contains("3 working days", error.Message);
    }

    [Fact]
    public async Task Pending_requests_count_against_the_balance()
    {
        f.Store.GiveBalance(f.Alice.Id, 4);
        await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct); // 3 days
        var error = await Assert.ThrowsAsync<DomainException>(() =>
            f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-21", "2026-12-22"), Ct)); // 2 days, only 1 left
        Assert.Contains("minus 3 in other pending requests", error.Message);
        await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-21", "2026-12-21"), Ct);
    }

    [Fact]
    public async Task Without_balance_nothing_can_be_requested()
    {
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CreateAsync(As(f.Bob), Body("2026-12-14", "2026-12-14"), Ct));
    }

    [Fact]
    public async Task Overlapping_active_requests_are_rejected()
    {
        f.Store.GiveBalance(f.Alice.Id, 20);
        var first = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct);
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-16", "2026-12-18"), Ct));

        // Updating a request may overlap its own old dates.
        var moved = await f.Leaves.UpdateAsync(As(f.Alice), first.Id, Body("2026-12-15", "2026-12-17", "Sick"), Ct);
        Assert.Equal("Sick", moved.LeaveType);

        // Cancelled and rejected requests no longer block the dates.
        await f.Leaves.CancelAsync(As(f.Alice), first.Id, Ct);
        await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-16", "2026-12-18"), Ct);
    }

    [Fact]
    public async Task Update_checks_balance_without_counting_itself()
    {
        f.Store.GiveBalance(f.Alice.Id, 3);
        var request = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct);
        await f.Leaves.UpdateAsync(As(f.Alice), request.Id, Body("2026-12-15", "2026-12-17"), Ct);
        await Assert.ThrowsAsync<DomainException>(() =>
            f.Leaves.UpdateAsync(As(f.Alice), request.Id, Body("2026-12-14", "2026-12-17"), Ct));
    }

    [Fact]
    public async Task Employees_cannot_change_other_peoples_or_approved_requests()
    {
        f.Store.GiveBalance(f.Alice.Id, 10);
        var request = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14"), Ct);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.CancelAsync(As(f.Bob), request.Id, Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.UpdateAsync(As(f.Bob), request.Id, Body("2026-12-15", "2026-12-15"), Ct));

        await f.Leaves.ApproveAsync(As(f.Manager), request.Id, null, Ct);
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CancelAsync(As(f.Alice), request.Id, Ct));
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.UpdateAsync(As(f.Alice), request.Id, Body("2026-12-15", "2026-12-15"), Ct));
    }

    [Fact]
    public async Task Logins_without_an_employee_get_a_friendly_error()
    {
        var error = await Assert.ThrowsAsync<DomainException>(() => f.Leaves.ListMineAsync(Admin, Ct));
        Assert.Contains("not linked to an employee", error.Message);
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CreateAsync(Admin, Body("2026-12-14", "2026-12-14"), Ct));
    }

    [Fact]
    public async Task Unknown_leave_type_is_rejected()
    {
        f.Store.GiveBalance(f.Alice.Id, 10);
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14", "Holiday"), Ct));
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14", "1"), Ct));
        var ok = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14", "earned"), Ct);
        Assert.Equal("Earned", ok.LeaveType);
    }

    [Fact]
    public async Task Manager_approval_deducts_the_balance()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        var request = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct);
        var approved = await f.Leaves.ApproveAsync(As(f.Manager), request.Id, "Enjoy", Ct);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal("m1", approved.ReviewedBy);
        Assert.Equal(2, f.Store.AvailableOf(f.Alice.Id));

        var balance = await f.Leaves.GetBalanceAsync(As(f.Alice), Ct);
        Assert.Equal(2, balance.Available);
        Assert.Equal(0, balance.PendingDays);
        Assert.Equal(3, balance.TakenThisYear);
    }

    [Fact]
    public async Task Reject_and_cancel_leave_the_balance_alone()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        var first = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-15"), Ct);
        var second = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-17", "2026-12-17"), Ct);
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.RejectAsync(As(f.Manager), first.Id, null, Ct));
        var rejected = await f.Leaves.RejectAsync(As(f.Manager), first.Id, "Team offsite", Ct);
        await f.Leaves.CancelAsync(As(f.Alice), second.Id, Ct);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal(5, f.Store.AvailableOf(f.Alice.Id));
        Assert.Equal(5, (await f.Leaves.GetBalanceAsync(As(f.Alice), Ct)).Requestable);
    }

    [Fact]
    public async Task Only_the_manager_or_an_admin_may_review()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        var request = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14"), Ct);

        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.ApproveAsync(As(f.Outsider), request.Id, null, Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.ApproveAsync(As(f.Bob), request.Id, null, Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.RejectAsync(As(f.Outsider), request.Id, "No", Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.ApproveAsync(As(f.Alice), request.Id, null, Ct));
        Assert.Equal(LeaveStatus.Pending, f.Store.Requests.Single().Status);

        var approved = await f.Leaves.ApproveAsync(Admin, request.Id, null, Ct);
        Assert.Equal("admin", approved.ReviewedBy);
    }

    [Fact]
    public async Task Admins_cannot_review_their_own_requests()
    {
        var adminEmployee = new Application.DTOs.LeaveActor(f.Outsider.Id, "boss", true);
        f.Store.GiveBalance(f.Outsider.Id, 5);
        var request = await f.Leaves.CreateAsync(adminEmployee, Body("2026-12-14", "2026-12-14"), Ct);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.ApproveAsync(adminEmployee, request.Id, null, Ct));
    }

    [Fact]
    public async Task Approval_fails_when_the_balance_is_short()
    {
        var balance = f.Store.GiveBalance(f.Alice.Id, 3);
        var request = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct);
        balance.Deduct(1, DateTime.UtcNow); // e.g. changed concurrently
        await Assert.ThrowsAsync<DomainException>(() => f.Leaves.ApproveAsync(As(f.Manager), request.Id, null, Ct));
        Assert.Equal(LeaveStatus.Pending, f.Store.Requests.Single().Status);
    }

    [Fact]
    public async Task Pending_list_is_all_for_admin_and_reports_for_managers()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        f.Store.GiveBalance(f.Outsider.Id, 5);
        await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-14"), Ct);
        await f.Leaves.CreateAsync(As(f.Outsider), Body("2026-12-15", "2026-12-15"), Ct);

        var all = await f.Leaves.ListPendingAsync(Admin, Ct);
        Assert.Equal(2, all.Count);
        Assert.Equal("FirstA1 LastA1", all[0].EmployeeName);

        var mine = await f.Leaves.ListPendingAsync(As(f.Manager), Ct);
        Assert.Equal(f.Alice.Id, Assert.Single(mine).EmployeeId);

        Assert.Empty(await f.Leaves.ListPendingAsync(As(f.Bob), Ct));
    }

    [Fact]
    public async Task Summary_counts_approved_working_days_inside_the_range()
    {
        f.Store.GiveBalance(f.Alice.Id, 20);
        f.Time.Now = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        var spanning = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-11-30", "2026-12-02"), Ct); // Mon-Wed, 1 day in Nov
        var december = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-10", "2026-12-14", "Sick"), Ct); // Thu-Mon, 3 days
        await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-21", "2026-12-21"), Ct); // stays pending: not counted
        await f.Leaves.ApproveAsync(As(f.Manager), spanning.Id, null, Ct);
        await f.Leaves.ApproveAsync(As(f.Manager), december.Id, null, Ct);

        var month = await f.Leaves.GetSummaryAsync(As(f.Manager), f.Alice.Id, 2026, 12, null, null, Ct);
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), (month.From, month.To));
        Assert.Equal(5, month.TotalDays);
        Assert.Equal(2, month.Leaves.Count);
        Assert.Equal(2, month.DaysByType["Casual"]);
        Assert.Equal(3, month.DaysByType["Sick"]);
        Assert.Equal("FirstA1 LastA1", month.EmployeeName);

        var range = await f.Leaves.GetSummaryAsync(Admin, f.Alice.Id, null, null, new(2026, 11, 1), new(2026, 12, 11), Ct);
        Assert.Equal(5, range.TotalDays); // 3 (Nov 30-Dec 2) + 2 (Dec 10-11)

        var november = await f.Leaves.GetSummaryAsync(As(f.Alice), null, 2026, 11, null, null, Ct);
        Assert.Equal(1, november.TotalDays);
    }

    [Fact]
    public async Task Summary_is_limited_to_self_reports_and_admins()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.GetSummaryAsync(As(f.Bob), f.Alice.Id, 2026, 12, null, null, Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Leaves.GetSummaryAsync(As(f.Manager), f.Outsider.Id, 2026, 12, null, null, Ct));
        await f.Leaves.GetSummaryAsync(As(f.Manager), f.Bob.Id, 2026, 12, null, null, Ct);
        await f.Leaves.GetSummaryAsync(Admin, f.Outsider.Id, 2026, 12, null, null, Ct);
    }

    [Theory]
    [InlineData(null, null, "2026-12-01", null)]
    [InlineData(2026, null, "2026-12-10", "2026-12-01")]
    [InlineData(2026, 13, null, null)]
    [InlineData(null, null, "2026-12-10", "2026-12-01")]
    public void Summary_range_needs_valid_parameters(int? year, int? month, string? from, string? to) =>
        Assert.Throws<DomainException>(() => f.Leaves.ResolveRange(year, month,
            from is null ? null : DateOnly.Parse(from), to is null ? null : DateOnly.Parse(to)));

    [Fact]
    public void Summary_range_defaults()
    {
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), f.Leaves.ResolveRange(null, null, null, null));
        Assert.Equal((new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31)), f.Leaves.ResolveRange(2025, null, null, null));
        Assert.Equal((new DateOnly(2024, 2, 1), new DateOnly(2024, 2, 29)), f.Leaves.ResolveRange(2024, 2, null, null));
    }

    [Fact]
    public async Task Check_is_true_only_on_dates_covered_by_pending_or_approved_leave()
    {
        f.Store.GiveBalance(f.Alice.Id, 20);
        var pending = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-14", "2026-12-16"), Ct);
        var approved = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-21", "2026-12-21"), Ct);
        var rejected = await f.Leaves.CreateAsync(As(f.Alice), Body("2026-12-28", "2026-12-28"), Ct);
        await f.Leaves.ApproveAsync(As(f.Manager), approved.Id, null, Ct);
        await f.Leaves.RejectAsync(As(f.Manager), rejected.Id, "No", Ct);

        async Task<bool> Check(Guid employee, string date) => (await f.Leaves.CheckAsync(employee, DateOnly.Parse(date), Ct)).HasLeave;
        Assert.True(await Check(f.Alice.Id, "2026-12-14"));
        Assert.True(await Check(f.Alice.Id, "2026-12-16"));
        Assert.False(await Check(f.Alice.Id, "2026-12-17"));
        Assert.True(await Check(f.Alice.Id, "2026-12-21"));
        Assert.False(await Check(f.Alice.Id, "2026-12-28"));
        Assert.False(await Check(f.Bob.Id, "2026-12-14"));

        await f.Leaves.CancelAsync(As(f.Alice), pending.Id, Ct);
        Assert.False(await Check(f.Alice.Id, "2026-12-15"));
    }
}
