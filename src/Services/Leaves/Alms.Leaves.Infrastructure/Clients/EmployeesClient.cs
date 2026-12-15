using System.Net;
using System.Net.Http.Json;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;

namespace Alms.Leaves.Infrastructure.Clients;

/// <summary>Typed client for the Employees service (registered with AddServiceClient).</summary>
internal sealed class EmployeesClient(HttpClient http) : IEmployeesClient
{
    public async Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct) =>
        await http.GetFromJsonAsync<List<EmployeeDto>>("api/employees", ct) ?? [];

    public async Task<EmployeeDto?> GetAsync(Guid id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/employees/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EmployeeDto>(ct);
    }

    public async Task<IReadOnlyList<EmployeeDto>> ListReportsAsync(Guid managerId, CancellationToken ct) =>
        await http.GetFromJsonAsync<List<EmployeeDto>>($"api/employees/{managerId}/reports", ct) ?? [];
}
