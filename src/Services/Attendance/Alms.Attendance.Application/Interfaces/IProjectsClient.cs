using Alms.Attendance.Application.DTOs;

namespace Alms.Attendance.Application.Interfaces;

/// <summary>Projects service. Failures throw (HttpRequestException or a Polly rejection).</summary>
public interface IProjectsClient
{
    /// <summary>GET api/projects/assignments?employeeId=</summary>
    Task<IReadOnlyList<ProjectAssignmentDto>> GetAssignmentsAsync(Guid employeeId, CancellationToken ct);
}
