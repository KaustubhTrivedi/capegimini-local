using Alms.Leaves.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Alms.Leaves.Api;

/// <summary>Turns <see cref="ForbiddenException"/> into 403 ProblemDetails with its message as the detail.</summary>
public sealed class ForbiddenExceptionFilter(ProblemDetailsFactory problems) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not ForbiddenException forbidden) return;
        var problem = problems.CreateProblemDetails(context.HttpContext, StatusCodes.Status403Forbidden,
            title: "Forbidden", detail: forbidden.Message);
        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
        context.ExceptionHandled = true;
    }
}
