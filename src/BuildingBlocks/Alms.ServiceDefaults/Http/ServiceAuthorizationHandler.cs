using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;

namespace Alms.ServiceDefaults.Http;

/// <summary>
/// Adds the bearer token to outgoing service-to-service requests:
/// <list type="bullet">
/// <item>inside an HTTP request, the caller's own <c>Authorization</c> header is forwarded, so the downstream
/// service applies the same user's roles;</item>
/// <item>inside an HTTP request without that header (anonymous endpoint), nothing is added;</item>
/// <item>outside any HTTP request (background job), a short-lived <c>System</c> token is minted.</item>
/// </list>
/// A header the caller set explicitly on the request message is left alone.
/// </summary>
public sealed class ServiceAuthorizationHandler(IHttpContextAccessor accessor, SystemTokenProvider systemTokens)
    : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.Headers.Authorization is null)
        {
            if (accessor.HttpContext is { } context)
            {
                var header = context.Request.Headers.Authorization.ToString();
                if (AuthenticationHeaderValue.TryParse(header, out var value))
                    request.Headers.Authorization = value;
            }
            else
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", systemTokens.GetToken());
            }
        }
        return base.SendAsync(request, ct);
    }
}
