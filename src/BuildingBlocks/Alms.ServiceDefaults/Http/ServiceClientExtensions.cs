using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;

namespace Alms.ServiceDefaults.Http;

public static class ServiceClientExtensions
{
    /// <summary>
    /// Registers a typed <see cref="HttpClient"/> for calling another ALMS service over REST.
    /// <list type="bullet">
    /// <item>BaseAddress comes from configuration <c>Services:{serviceName}</c>, e.g. <c>Services:Projects</c>
    /// (<c>http://projects-api:8080</c> in Compose, <c>http://localhost:5103</c> in the devcontainer).</item>
    /// <item><see cref="ServiceAuthorizationHandler"/> forwards the caller's bearer token, or mints a
    /// <c>System</c> token when there is no HTTP request.</item>
    /// <item>The standard resilience handler adds timeouts, retries (GET/HEAD/OPTIONS only) and a circuit breaker.</item>
    /// </list>
    /// Failures surface as <see cref="HttpRequestException"/> or a Polly rejection, which the global exception
    /// handler turns into 503 ProblemDetails. Use relative paths such as <c>api/projects/assignments</c>.
    /// </summary>
    public static IHttpClientBuilder AddServiceClient<TInterface, TImplementation>(
        this IServiceCollection services, IConfiguration configuration, string serviceName)
        where TInterface : class
        where TImplementation : class, TInterface
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        var key = $"Services:{serviceName}";

        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<SystemTokenProvider>();
        services.TryAddTransient<ServiceAuthorizationHandler>();

        var builder = services.AddHttpClient<TInterface, TImplementation>(client =>
        {
            var address = configuration[key];
            if (string.IsNullOrWhiteSpace(address) || !Uri.TryCreate(address, UriKind.Absolute, out var uri))
                throw new InvalidOperationException($"Configure {key} with the base URL of the {serviceName} service.");
            client.BaseAddress = uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
        });
        builder.AddHttpMessageHandler<ServiceAuthorizationHandler>();
        builder.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
        return builder;
    }
}
