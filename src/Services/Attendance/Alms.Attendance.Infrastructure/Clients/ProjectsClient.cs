using System.Net.Http.Json;
using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Alms.Attendance.Infrastructure.Clients;

public sealed class ProjectsClient(HttpClient http, ILogger<ProjectsClient> logger) : IProjectsClient
{
    public async Task<IReadOnlyList<ProjectAssignmentDto>> GetAssignmentsAsync(Guid employeeId, CancellationToken ct)
    {
        try
        {
            return await http.GetFromJsonAsync<List<ProjectAssignmentDto>>($"api/projects/assignments?employeeId={employeeId}", ct) ?? [];
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogFailure(ex, employeeId);
            throw;
        }
    }

    private void LogFailure(Exception ex, Guid employeeId)
    {
        logger.LogWarning(ex, "Projects assignments lookup failed for employee {EmployeeId}", employeeId);
    }
}
