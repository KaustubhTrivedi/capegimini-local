namespace Alms.Projects.Application.DTOs;

public sealed record UpdateProjectRequest(string Code, string Name, DateOnly StartDate);
