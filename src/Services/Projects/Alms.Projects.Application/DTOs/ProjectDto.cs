namespace Alms.Projects.Application.DTOs;

public sealed record ProjectDto(Guid Id, string Code, string Name, DateOnly StartDate);
