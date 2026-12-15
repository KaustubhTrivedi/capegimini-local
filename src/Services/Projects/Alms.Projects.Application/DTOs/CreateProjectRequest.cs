namespace Alms.Projects.Application.DTOs;

public sealed record CreateProjectRequest(string Code, string Name, DateOnly StartDate);
