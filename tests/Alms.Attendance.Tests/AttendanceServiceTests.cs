using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Exceptions;
using Alms.Attendance.Application.Services;
using Alms.SharedKernel;

namespace Alms.Attendance.Tests;

public sealed class AttendanceServiceTests
{
    private readonly Fixture f = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static SaveAttendanceEntryRequest Entry(string code = "ALPHA", decimal hours = 8, DateOnly? date = null)
        => new(code, date ?? Fixture.Today, hours);

    [Fact]
    public async Task Create_auto_approves_an_assigned_project_and_leaves_others_pending()
    {
        var approved = await f.Service.CreateAsync(f.Alice, Entry(), Ct);
        var pending = await f.Service.CreateAsync(f.Alice, Entry("BETA", 1), Ct);

        Assert.Equal("Approved", approved.Status);
        Assert.True(approved.AutoApproved);
        Assert.Equal(f.AliceId, approved.EmployeeId);
        Assert.Equal("Pending", pending.Status);
    }

    [Fact]
    public async Task Create_stays_pending_on_leave_or_when_leaves_is_unavailable()
    {
        f.Leaves.Leaves.Add((f.AliceId, Fixture.Today));
        Assert.Equal("Pending", (await f.Service.CreateAsync(f.Alice, Entry(), Ct)).Status);

        f.Leaves.Failure = new HttpRequestException("Leaves is down");
        Assert.Equal("Pending", (await f.Service.CreateAsync(f.Bob, Entry(), Ct)).Status);
    }

    [Fact]
    public async Task Logins_without_an_employee_get_a_friendly_400()
    {
        var ex = await Assert.ThrowsAsync<DomainException>(() => f.Service.CreateAsync(f.Admin, Entry(), Ct));
        Assert.Contains("not linked to an employee", ex.Message);
    }

    [Fact]
    public async Task Duplicate_project_and_date_and_more_than_24_hours_a_day_are_rejected()
    {
        await f.Service.CreateAsync(f.Alice, Entry(hours: 20), Ct);

        await Assert.ThrowsAsync<DomainException>(() => f.Service.CreateAsync(f.Alice, Entry("alpha", 1), Ct));
        var ex = await Assert.ThrowsAsync<DomainException>(() => f.Service.CreateAsync(f.Alice, Entry("BETA", 4.5m), Ct));
        Assert.Contains("24", ex.Message);
        await f.Service.CreateAsync(f.Alice, Entry("BETA", 4), Ct);
        await f.Service.CreateAsync(f.Bob, Entry(hours: 20), Ct); // Other employees are independent.
    }

    [Fact]
    public async Task Update_re_evaluates_a_reviewed_entry_and_excludes_itself_from_the_daily_total()
    {
        var created = await f.Service.CreateAsync(f.Alice, Entry("BETA", 20), Ct);
        await f.Service.RejectAsync(f.Manager, created.Id, new("Not your project"), Ct);

        var updated = await f.Service.UpdateAsync(f.Alice, created.Id, Entry("ALPHA", 24), Ct);

        Assert.Equal("Approved", updated.Status);
        Assert.Null(updated.ReviewComment);
    }

    [Fact]
    public async Task Only_the_owner_can_update_or_delete_an_entry()
    {
        var created = await f.Service.CreateAsync(f.Alice, Entry(), Ct);

        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.UpdateAsync(f.Bob, created.Id, Entry(hours: 1), Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.UpdateAsync(f.Manager, created.Id, Entry(hours: 1), Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.DeleteAsync(f.Bob, created.Id, Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => f.Service.DeleteAsync(f.Alice, Guid.NewGuid(), Ct));

        await f.Service.DeleteAsync(f.Alice, created.Id, Ct);
        Assert.Empty(f.Repository.Items);
    }

    [Fact]
    public async Task The_manager_of_the_employee_can_approve()
    {
        var created = await f.Service.CreateAsync(f.Alice, Entry("BETA"), Ct);

        var approved = await f.Service.ApproveAsync(f.Manager, created.Id, new(null), Ct);

        Assert.Equal("Approved", approved.Status);
        Assert.False(approved.AutoApproved);
        Assert.Equal(f.ManagerId, approved.ReviewedBy);
    }

    [Fact]
    public async Task Admin_can_review_anyone_and_is_recorded_by_login_id()
    {
        var created = await f.Service.CreateAsync(f.Alice, Entry("BETA"), Ct);
        var rejected = await f.Service.RejectAsync(f.Admin, created.Id, new("Wrong code"), Ct);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal(f.Admin.UserId, rejected.ReviewedBy);
    }

    [Fact]
    public async Task Colleagues_outsiders_and_the_employee_cannot_review()
    {
        var created = await f.Service.CreateAsync(f.Alice, Entry("BETA"), Ct);

        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.ApproveAsync(f.Bob, created.Id, new(null), Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.RejectAsync(f.Outsider, created.Id, new("no"), Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.ApproveAsync(f.Alice, created.Id, new(null), Ct));
        // An admin whose login is linked to the employee still cannot review their own entry.
        var adminAlice = new Caller(Guid.NewGuid(), f.AliceId, true);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.ApproveAsync(adminAlice, created.Id, new(null), Ct));
        Assert.Equal("Pending", f.Repository.Items.Single().Status.ToString());
    }

    [Fact]
    public async Task Pending_lists_reports_for_managers_and_everything_for_admins()
    {
        await f.Service.CreateAsync(f.Alice, Entry("BETA"), Ct);
        await f.Service.CreateAsync(f.Bob, Entry(), Ct); // Auto-approved.
        await f.Service.CreateAsync(f.Outsider, Entry("GAMMA"), Ct);

        var manager = await f.Service.ListPendingAsync(f.Manager, Ct);
        var admin = await f.Service.ListPendingAsync(f.Admin, Ct);
        var employee = await f.Service.ListPendingAsync(f.Alice, Ct);

        Assert.Equal([f.AliceId], manager.Select(x => x.EmployeeId));
        Assert.Equal(2, admin.Count);
        Assert.Empty(employee);
    }

    [Fact]
    public async Task Project_attendance_totals_cover_the_period_and_scope()
    {
        var monday = new DateOnly(2026, 12, 14);
        await f.Service.CreateAsync(f.Alice, Entry(hours: 8, date: monday), Ct);
        await f.Service.CreateAsync(f.Alice, Entry(hours: 6, date: Fixture.Today), Ct);
        await f.Service.CreateAsync(f.Bob, Entry(hours: 4, date: new DateOnly(2026, 12, 20)), Ct); // Sunday, same week.
        await f.Service.CreateAsync(f.Bob, Entry(hours: 2, date: new DateOnly(2026, 12, 1)), Ct);
        await f.Service.CreateAsync(f.Outsider, Entry(hours: 3, date: Fixture.Today), Ct); // Not assigned: pending.
        var moved = await f.Service.CreateAsync(f.Bob, Entry(hours: 5, date: new DateOnly(2026, 12, 13)), Ct); // Previous week, then moved to BETA.
        await f.Service.UpdateAsync(f.Bob, moved.Id, Entry("BETA", 5, new DateOnly(2026, 12, 13)), Ct);

        var day = await f.Service.GetProjectAttendanceAsync(f.Admin, "ALPHA", "day", Fixture.Today, Ct);
        Assert.Equal((9m, 6m), (day.TotalHours, day.ApprovedHours));

        var week = await f.Service.GetProjectAttendanceAsync(f.Admin, "ALPHA", "week", Fixture.Today, Ct);
        Assert.Equal((monday, new DateOnly(2026, 12, 20)), (week.From, week.To));
        Assert.Equal(21m, week.TotalHours);

        var month = await f.Service.GetProjectAttendanceAsync(f.Manager, "ALPHA", "month", Fixture.Today, Ct);
        Assert.Equal(20m, month.TotalHours); // Outsider is not the manager's report.
        Assert.Equal(14m, month.Totals.Single(t => t.EmployeeId == f.AliceId).TotalHours);
        Assert.Equal(6m, month.Totals.Single(t => t.EmployeeId == f.BobId).ApprovedHours);

        await Assert.ThrowsAsync<ForbiddenException>(() => f.Service.GetProjectAttendanceAsync(f.Alice, "ALPHA", "day", null, Ct));
        await Assert.ThrowsAsync<DomainException>(() => f.Service.GetProjectAttendanceAsync(f.Admin, "ALPHA", "year", null, Ct));
    }

    [Fact]
    public async Task Rejected_entries_are_listed_but_not_counted()
    {
        var entry = await f.Service.CreateAsync(f.Alice, Entry("BETA", 3), Ct);
        await f.Service.RejectAsync(f.Manager, entry.Id, new("No"), Ct);

        var report = await f.Service.GetProjectAttendanceAsync(f.Admin, "BETA", "day", Fixture.Today, Ct);

        Assert.Single(report.Entries);
        Assert.Equal(0m, report.TotalHours);
    }

    [Theory]
    [InlineData("2026-12-14", "2026-12-14", "2026-12-20")] // Monday
    [InlineData("2026-12-20", "2026-12-14", "2026-12-20")] // Sunday
    [InlineData("2027-01-01", "2026-12-28", "2027-01-03")] // ISO week across a year boundary
    public void Week_is_monday_to_sunday(string date, string from, string to)
    {
        var (_, start, end) = AttendanceService.Range("week", DateOnly.Parse(date));
        Assert.Equal((DateOnly.Parse(from), DateOnly.Parse(to)), (start, end));
    }

    [Fact]
    public async Task Mine_defaults_to_the_current_month_and_validates_the_range()
    {
        await f.Service.CreateAsync(f.Alice, Entry(date: new DateOnly(2026, 11, 30)), Ct);
        await f.Service.CreateAsync(f.Alice, Entry(date: Fixture.Today), Ct);
        await f.Service.CreateAsync(f.Bob, Entry(date: Fixture.Today), Ct);

        Assert.Single(await f.Service.ListMineAsync(f.Alice, null, null, Ct));
        Assert.Equal(2, (await f.Service.ListMineAsync(f.Alice, new(2026, 11, 1), new(2026, 12, 31), Ct)).Count);
        await Assert.ThrowsAsync<DomainException>(() => f.Service.ListMineAsync(f.Alice, new(2026, 12, 2), new(2026, 12, 1), Ct));
    }
}
