namespace Alms.Projects.Domain;

public sealed class ProjectAssignment
{
    public Guid ProjectId { get; init; }
    public Guid EmployeeId { get; init; }
}
