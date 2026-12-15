namespace Alms.Leaves.Application;

/// <summary>The caller may not act on this resource. The API maps it to 403 ProblemDetails.</summary>
public sealed class ForbiddenException(string message) : Exception(message);
