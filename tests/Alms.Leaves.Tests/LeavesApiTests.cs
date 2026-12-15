using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Alms.Auth;
using Alms.Leaves.Api;
using Alms.Leaves.Api.Controllers;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Alms.ServiceDefaults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alms.Leaves.Tests;

/// <summary>The real controllers, auth and error mapping on a TestServer, with in-memory repositories.</summary>
public sealed class LeavesApiTests : IAsyncLifetime
{
    private const string SigningKey = "test-signing-key-for-alms-leaves-tests-only";
    private readonly LeavesFixture f = new();
    private WebApplication app = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = SigningKey,
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience",
        });
        builder.AddServiceDefaults();
        builder.Services.AddSingleton<ILeaveRequestRepository>(f.Store);
        builder.Services.AddSingleton<ILeaveBalanceRepository>(f.Store);
        builder.Services.AddSingleton<IEmployeesClient>(f.People);
        builder.Services.AddSingleton(f.Options);
        // The fake clock goes to the services only: token validation keeps the real clock.
        builder.Services.AddScoped<ILeaveRequestService>(_ => f.Leaves);
        builder.Services.AddScoped<ILeaveCreditService>(_ => f.Credits);
        builder.Services.AddControllers(o => o.Filters.Add<ForbiddenExceptionFilter>())
            .AddApplicationPart(typeof(LeaveRequestsController).Assembly);
        app = builder.Build();
        app.MapServiceDefaults("leaves");
        app.MapControllers().RequireAuthorization();
        await app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient Client(string role, Guid? employeeId, string name = "user")
    {
        var claims = new Dictionary<string, object> { [AlmsClaims.Subject] = Guid.NewGuid().ToString(), [AlmsClaims.Name] = name, [AlmsClaims.Role] = role };
        if (employeeId is { } id) claims[AlmsClaims.EmployeeId] = id.ToString();
        var token = app.Services.GetRequiredService<JwtTokenFactory>().Create(claims, TimeSpan.FromMinutes(5));
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
    }

    [Fact]
    public async Task Check_requires_a_token_and_accepts_the_system_role()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        await f.Leaves.CreateAsync(LeavesFixture.As(f.Alice), LeavesFixture.Body("2026-12-14", "2026-12-15"), Ct);
        var url = $"/api/leaves/check?employeeId={f.Alice.Id}&date=2026-12-15";

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.GetTestClient().GetAsync(url, Ct)).StatusCode);

        var system = Client(Roles.System, null, "system:attendance");
        var json = await system.GetStringAsync(url, Ct);
        Assert.Equal("""{"hasLeave":true}""", json);
        Assert.Equal("""{"hasLeave":false}""",
            await system.GetStringAsync($"/api/leaves/check?employeeId={f.Alice.Id}&date=2026-12-16", Ct));

        var missing = await system.GetAsync($"/api/leaves/check?employeeId={f.Alice.Id}", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task Approve_by_someone_other_than_the_manager_is_403_problem_details()
    {
        f.Store.GiveBalance(f.Alice.Id, 5);
        var alice = Client(Roles.Employee, f.Alice.Id, "alice");
        var created = await alice.PostAsJsonAsync("/api/leaves",
            new { leaveType = "Casual", startDate = "2026-12-14", endDate = "2026-12-15", reason = "Trip", employeeId = f.Outsider.Id }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var request = (await created.Content.ReadFromJsonAsync<LeaveRequestDto>(Ct))!;
        Assert.Equal(f.Alice.Id, request.EmployeeId); // body employeeId is ignored

        var outsider = Client(Roles.Manager, f.Outsider.Id, "outsider");
        var denied = await outsider.PostAsJsonAsync($"/api/leaves/{request.Id}/approve", new { }, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var problem = await denied.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Contains("manager or an administrator", problem?.Detail);

        var manager = Client(Roles.Employee, f.Manager.Id, "boss");
        var approved = await manager.PostAsync($"/api/leaves/{request.Id}/approve", null, Ct);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var balance = await alice.GetFromJsonAsync<LeaveBalanceDto>("/api/leaves/balance", Ct);
        Assert.Equal(3, balance!.Available);
    }

    [Fact]
    public async Task Business_rule_failures_are_400_with_a_detail()
    {
        var alice = Client(Roles.Employee, f.Alice.Id);
        var response = await alice.PostAsJsonAsync("/api/leaves",
            new { leaveType = "Casual", startDate = "2026-12-14", endDate = "2026-12-14" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Contains("Not enough leave balance", problem?.Detail);

        var admin = Client(Roles.Admin, null);
        var noEmployee = await admin.GetAsync("/api/leaves/mine", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, noEmployee.StatusCode);
    }

    [Fact]
    public async Task Only_admins_and_system_can_run_the_credit()
    {
        var employee = Client(Roles.Employee, f.Alice.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.PostAsync("/api/leaves/credits/run?year=2026&month=12", null, Ct)).StatusCode);

        var admin = Client(Roles.Admin, null);
        var result = await (await admin.PostAsync("/api/leaves/credits/run?year=2026&month=12", null, Ct))
            .Content.ReadFromJsonAsync<CreditRunResultDto>(Ct);
        Assert.Equal(4, result!.Credited);
    }
}
