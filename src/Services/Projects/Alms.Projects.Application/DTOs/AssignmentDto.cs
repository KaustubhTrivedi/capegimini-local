namespace Alms.Projects.Application.DTOs;

/// <summary>An employee's assignment to a project, with the project's code and name for display.</summary>
public sealed record AssignmentDto(Guid ProjectId, string ProjectCode, string ProjectName, Guid EmployeeId);
