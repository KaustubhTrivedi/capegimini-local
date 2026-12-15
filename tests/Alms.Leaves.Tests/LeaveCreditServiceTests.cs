using Alms.Leaves.Application.Interfaces;
using Alms.SharedKernel;

namespace Alms.Leaves.Tests;

public sealed class LeaveCreditServiceTests
{
    private readonly LeavesFixture f = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Credits_each_employee_by_grade()
    {
        var odd = f.People.AddEmployee("X1", " g5 ");
        var result = await f.Credits.RunAsync(2026, 12, Ct);

        Assert.Equal(5, result.Credited);
        Assert.Empty(result.Skipped);
        Assert.Equal(1.75m, f.Store.AvailableOf(f.Manager.Id));
        Assert.Equal(1.25m, f.Store.AvailableOf(f.Alice.Id));
        Assert.Equal(1.0m, f.Store.AvailableOf(f.Bob.Id));
        Assert.Equal(1.5m, f.Store.AvailableOf(f.Outsider.Id));
        Assert.Equal(2.0m, f.Store.AvailableOf(odd.Id));
    }

    [Fact]
    public async Task A_second_run_for_the_same_month_adds_nothing()
    {
        await f.Credits.RunAsync(2026, 12, Ct);
        var again = await f.Credits.RunAsync(2026, 12, Ct);

        Assert.Equal(0, again.Credited);
        Assert.Equal(4, again.AlreadyCredited);
        Assert.Equal(1.25m, f.Store.AvailableOf(f.Alice.Id));
        Assert.Equal(4, f.Store.Credits.Count);
    }

    [Fact]
    public async Task Each_month_adds_to_the_balance()
    {
        await f.Credits.RunAsync(2026, 11, Ct);
        await f.Credits.RunAsync(2026, 12, Ct);
        Assert.Equal(2.5m, f.Store.AvailableOf(f.Alice.Id));
        Assert.Equal(2.5m, await f.Store.CreditedDaysAsync(f.Alice.Id, 2026, Ct));
    }

    [Fact]
    public async Task Unknown_grades_get_nothing_and_are_reported()
    {
        var unknown = f.People.AddEmployee("U1", "G9");
        var blank = f.People.AddEmployee("U2", "");
        var result = await f.Credits.RunAsync(2026, 12, Ct);

        Assert.Equal(4, result.Credited);
        Assert.Equal([unknown.Id, blank.Id], result.Skipped.Select(s => s.EmployeeId));
        Assert.DoesNotContain(f.Store.Balances, b => b.EmployeeId == unknown.Id);
    }

    [Fact]
    public async Task A_concurrent_run_that_wins_the_unique_index_is_counted_as_already_credited()
    {
        var people = new FakeEmployeesClient();
        var only = people.AddEmployee("Z1", "G3");
        // The other instance commits its credit between our check and our save.
        f.Store.NextCreditSaves.Enqueue(CreditSaveResult.Duplicate);
        f.Store.OnCreditSaveFailed = () =>
        {
            f.Store.GiveBalance(only.Id, 1.5m);
            f.Store.Credits.Add(Alms.Leaves.Domain.Entities.LeaveCredit.Create(only.Id, 2026, 12, "G3", 1.5m, DateTime.UtcNow));
        };
        var service = new Alms.Leaves.Application.Services.LeaveCreditService(people, f.Store, f.Options, f.Time);

        var result = await service.RunAsync(2026, 12, Ct);

        Assert.Equal(0, result.Credited);
        Assert.Equal(1, result.AlreadyCredited);
        Assert.Equal(1.5m, f.Store.AvailableOf(only.Id));
        Assert.Single(f.Store.Credits);
    }

    [Fact]
    public async Task Repeated_conflicts_are_skipped_for_the_next_run()
    {
        var people = new FakeEmployeesClient();
        people.AddEmployee("Z1", "G3");
        for (var i = 0; i < 3; i++) f.Store.NextCreditSaves.Enqueue(CreditSaveResult.Conflict);
        var service = new Alms.Leaves.Application.Services.LeaveCreditService(people, f.Store, f.Options, f.Time);

        var result = await service.RunAsync(2026, 12, Ct);

        Assert.Equal(0, result.Credited);
        Assert.Single(result.Skipped);
        Assert.Equal(1, (await service.RunAsync(2026, 12, Ct)).Credited);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 1)]
    public async Task Rejects_invalid_months(int year, int month) =>
        await Assert.ThrowsAsync<DomainException>(() => f.Credits.RunAsync(year, month, Ct));
}
