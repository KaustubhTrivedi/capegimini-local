namespace Alms.Projects.Domain.Entities;

public sealed class ProjectAssignment
{
    public Guid ProjectId { get; init; }
    public Guid EmployeeId { get; init; }
}
