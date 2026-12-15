using Alms.Attendance.Application.Services;

namespace Alms.Attendance.Tests;

public sealed class AutoApprovalPolicyTests
{
    private readonly FakeProjectsClient projects = new();
    private readonly FakeLeavesClient leaves = new();
    private readonly Guid employee = Guid.NewGuid();
    private readonly DateOnly day = new(2026, 12, 15);

    private Task<bool> Check(string code) =>
        new AutoApprovalPolicy(projects, leaves).CanAutoApproveAsync(employee, code, day, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Assigned_and_not_on_leave_is_approved()
    {
        projects.Assign(employee, "ALPHA");
        Assert.True(await Check("alpha")); // Codes compare case-insensitively.
    }

    [Fact]
    public async Task Not_assigned_is_pending_without_asking_leaves()
    {
        projects.Assign(employee, "ALPHA");
        Assert.False(await Check("BETA"));
        Assert.Equal(0, leaves.Calls);
    }

    [Fact]
    public async Task On_leave_is_pending()
    {
        projects.Assign(employee, "ALPHA");
        leaves.Leaves.Add((employee, day));
        Assert.False(await Check("ALPHA"));
    }

    [Theory]
    [InlineData("http")]
    [InlineData("timeout")]
    public async Task Leaves_failure_is_pending_not_an_error(string kind)
    {
        projects.Assign(employee, "ALPHA");
        leaves.Failure = kind == "http"
            ? new HttpRequestException("404", null, System.Net.HttpStatusCode.NotFound)
            : new TaskCanceledException("timed out");
        Assert.False(await Check("ALPHA"));
    }

    [Fact]
    public async Task Projects_failure_is_pending_not_an_error()
    {
        projects.Failure = new HttpRequestException("unavailable");
        Assert.False(await Check("ALPHA"));
    }
}
