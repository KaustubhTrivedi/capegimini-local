using Alms.SharedKernel;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Alms.ServiceDefaults;

/// <summary>
/// Turns every unhandled exception into an RFC 7807 ProblemDetails response with a
/// user-friendly message. The Angular app shows these on its common error page.
/// 400 DomainException / duplicate key, 404 NotFoundException, 503 failed downstream service call, 500 otherwise.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Message),
            Microsoft.EntityFrameworkCore.DbUpdateException { InnerException: Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 } }
                => (400, "Duplicate entry", "That code, email, username or assignment is already in use."),
            ForbiddenException e => (StatusCodes.Status403Forbidden, "Forbidden", e.Message),
            DomainException e => (StatusCodes.Status400BadRequest, "Invalid request", e.Message),
            // A call to another ALMS service failed (unreachable, timed out, circuit open or non-success status).
            HttpRequestException or Polly.ExecutionRejectedException
                => (StatusCodes.Status503ServiceUnavailable, "Service unavailable",
                    "A dependent service is unavailable. Please try again later."),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong",
                  "An unexpected error occurred. Please try again later."),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception");

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
    }
}
