using System.Net.Http.Json;
using Alms.Attendance.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Alms.Attendance.Infrastructure.Clients;

public sealed class LeavesClient(HttpClient http, ILogger<LeavesClient> logger) : ILeavesClient
{
    private sealed record LeaveCheckResponse(bool HasLeave);

    public async Task<bool> HasLeaveAsync(Guid employeeId, DateOnly date, CancellationToken ct)
    {
        try
        {
            var result = await http.GetFromJsonAsync<LeaveCheckResponse>(
                $"api/leaves/check?employeeId={employeeId}&date={date:yyyy-MM-dd}", ct);
            return result?.HasLeave ?? throw new HttpRequestException("Leaves check returned an empty body.");
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogFailure(ex, employeeId, date);
            throw;
        }
    }

    private void LogFailure(Exception ex, Guid employeeId, DateOnly date)
    {
        logger.LogWarning(ex, "Leaves check failed for employee {EmployeeId} on {Date}; the entry stays Pending",
            employeeId, date);
    }
}
