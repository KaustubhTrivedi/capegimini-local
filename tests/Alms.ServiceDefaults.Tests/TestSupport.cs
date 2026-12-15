using System.Net.Http.Json;
using System.Text;
using Alms.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Alms.ServiceDefaults.Tests;

public sealed record EchoResponse(string Authorization, string PathAndQuery, string Host);

public interface IEchoClient
{
    Task<EchoResponse> GetAsync(string path, CancellationToken ct = default);
}

/// <summary>A typed client like the ones services write in Infrastructure/Clients.</summary>
public sealed class EchoClient(HttpClient http) : IEchoClient
{
    public async Task<EchoResponse> GetAsync(string path, CancellationToken ct = default)
        => (await http.GetFromJsonAsync<EchoResponse>(path, ct))!;
}

/// <summary>A downstream service on an in-memory TestServer that echoes what it received.</summary>
public sealed class EchoServer : IAsyncDisposable
{
    private readonly WebApplication app;

    private EchoServer(WebApplication app) => this.app = app;

    public static async Task<EchoServer> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        app.MapGet("/{**path}", (HttpRequest r) =>
            new EchoResponse(r.Headers.Authorization.ToString(), r.Path + r.QueryString, r.Host.Host));
        await app.StartAsync();
        return new EchoServer(app);
    }

    public HttpMessageHandler CreateHandler() => app.GetTestServer().CreateHandler();

    public ValueTask DisposeAsync() => app.DisposeAsync();
}

public sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;
    public override DateTimeOffset GetUtcNow() => Now;
}

public static class TestJwt
{
    public const string SigningKey = "test-signing-key-for-alms-unit-tests-only";

    public static readonly JwtSettings Settings =
        new("test-issuer", "test-audience", new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)));

    public static Dictionary<string, string?> Configuration(string echoAddress = "http://echo-api:8080") => new()
    {
        ["Jwt:SigningKey"] = SigningKey,
        ["Jwt:Issuer"] = Settings.Issuer,
        ["Jwt:Audience"] = Settings.Audience,
        ["Services:Echo"] = echoAddress,
    };

    /// <summary>The services a host built with AddServiceDefaults would have for AddServiceClient.</summary>
    public static ServiceProvider BuildClientServices(EchoServer? server, TimeProvider? time = null, bool withAddress = true)
    {
        var settings = Configuration();
        if (!withAddress) settings.Remove("Services:Echo");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Settings);
        services.AddSingleton(time ?? TimeProvider.System);
        services.AddSingleton<JwtTokenFactory>();
        services.AddSingleton<IHostEnvironment>(new TestEnvironment());
        var client = Http.ServiceClientExtensions.AddServiceClient<IEchoClient, EchoClient>(services, configuration, "Echo");
        if (server is not null) client.ConfigurePrimaryHttpMessageHandler(server.CreateHandler);
        return services.BuildServiceProvider();
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Alms.Test.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
