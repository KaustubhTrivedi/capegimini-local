namespace Alms.Projects.Application.Projects;

public sealed record ProjectDto(Guid Id, string Code, string Name, DateOnly StartDate);

public sealed record CreateProjectRequest(string Code, string Name, DateOnly StartDate);
