using Alms.Attendance.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Alms.Attendance.Api;

/// <summary>Turns <see cref="ForbiddenException"/> into a 403 ProblemDetails with its message as the detail.</summary>
internal sealed class ForbiddenExceptionFilter(ProblemDetailsFactory problems) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not ForbiddenException e) return;
        var problem = problems.CreateProblemDetails(context.HttpContext, StatusCodes.Status403Forbidden, "Forbidden", detail: e.Message);
        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
        context.ExceptionHandled = true;
    }
}
