using Alms.Auth;
using Alms.ServiceDefaults.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Alms.ServiceDefaults.Tests;

public sealed class ServiceClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Uses_base_address_from_Services_configuration()
    {
        await using var server = await EchoServer.StartAsync();
        await using var services = TestJwt.BuildClientServices(server);

        var echo = await services.GetRequiredService<IEchoClient>().GetAsync("api/projects/assignments?employeeId=1", Ct);

        Assert.Equal("echo-api", echo.Host);
        Assert.Equal("/api/projects/assignments?employeeId=1", echo.PathAndQuery);
    }

    [Fact]
    public async Task Forwards_the_callers_Authorization_header_inside_a_request()
    {
        await using var server = await EchoServer.StartAsync();
        await using var services = TestJwt.BuildClientServices(server);
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer user-token";
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = context;

        var echo = await services.GetRequiredService<IEchoClient>().GetAsync("api/x", Ct);

        Assert.Equal("Bearer user-token", echo.Authorization);
    }

    [Fact]
    public async Task Sends_no_token_for_an_anonymous_request()
    {
        await using var server = await EchoServer.StartAsync();
        await using var services = TestJwt.BuildClientServices(server);
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext();

        var echo = await services.GetRequiredService<IEchoClient>().GetAsync("api/x", Ct);

        Assert.Equal("", echo.Authorization);
    }

    [Fact]
    public async Task Mints_a_short_lived_System_token_outside_a_request()
    {
        await using var server = await EchoServer.StartAsync();
        await using var services = TestJwt.BuildClientServices(server);
        Assert.Null(services.GetRequiredService<IHttpContextAccessor>().HttpContext);

        var echo = await services.GetRequiredService<IEchoClient>().GetAsync("api/x", Ct);

        Assert.StartsWith("Bearer ", echo.Authorization);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            echo.Authorization["Bearer ".Length..], JwtAuthentication.CreateValidationParameters(TestJwt.Settings));
        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.True(result.ClaimsIdentity.HasClaim(AlmsClaims.Role, Roles.System));
        Assert.Equal("system:Alms.Test.Api", result.ClaimsIdentity.FindFirst(AlmsClaims.Subject)?.Value);
        var token = (JsonWebToken)result.SecurityToken;
        Assert.InRange(token.ValidTo - DateTime.UtcNow, TimeSpan.FromMinutes(4), SystemTokenProvider.Lifetime);
    }

    [Fact]
    public async Task Reuses_the_System_token_until_shortly_before_expiry()
    {
        var time = new ManualTimeProvider(DateTimeOffset.UtcNow);
        await using var server = await EchoServer.StartAsync();
        await using var services = TestJwt.BuildClientServices(server, time);
        var tokens = services.GetRequiredService<SystemTokenProvider>();

        var first = tokens.GetToken();
        time.Now += TimeSpan.FromMinutes(3);
        Assert.Equal(first, tokens.GetToken());
        time.Now += TimeSpan.FromMinutes(1.5);
        Assert.NotEqual(first, tokens.GetToken());
    }

    [Fact]
    public void Missing_service_address_fails_with_a_clear_message()
    {
        using var provider = TestJwt.BuildClientServices(server: null, withAddress: false);

        var error = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IEchoClient>());
        Assert.Contains("Services:Echo", error.Message);
    }
}
