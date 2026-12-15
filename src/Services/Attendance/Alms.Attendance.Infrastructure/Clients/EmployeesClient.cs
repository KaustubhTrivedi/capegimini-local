using System.Net;
using System.Net.Http.Json;
using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Interfaces;

namespace Alms.Attendance.Infrastructure.Clients;

public sealed class EmployeesClient(HttpClient http) : IEmployeesClient
{
    public async Task<IReadOnlyList<EmployeeSummaryDto>> GetReportsAsync(Guid managerId, CancellationToken ct)
        => await http.GetFromJsonAsync<List<EmployeeSummaryDto>>($"api/employees/{managerId}/reports", ct) ?? [];

    public async Task<EmployeeSummaryDto?> GetAsync(Guid id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/employees/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EmployeeSummaryDto>(ct);
    }
}
