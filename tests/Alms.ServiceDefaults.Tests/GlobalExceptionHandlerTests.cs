using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;

namespace Alms.ServiceDefaults.Tests;

public sealed class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData("http")]
    [InlineData("rejected")]
    public async Task Failed_downstream_call_becomes_503_problem_details(string failure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(TestJwt.Configuration());
        builder.AddServiceDefaults();
        await using var app = builder.Build();
        app.MapServiceDefaults("test");
        app.MapGet("/fail", string () =>
        {
            if (failure == "http") throw new HttpRequestException("Connection refused (projects-api:8080)");
            throw new Polly.CircuitBreaker.BrokenCircuitException();
        });
        await app.StartAsync(TestContext.Current.CancellationToken);

        var response = await app.GetTestClient().GetAsync("/fail", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.Equal("A dependent service is unavailable. Please try again later.", problem?.Detail);
    }
}
