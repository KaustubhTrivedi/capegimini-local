using Alms.Attendance.Application.DTOs;

namespace Alms.Attendance.Application.Interfaces;

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceEntryDto>> ListMineAsync(Caller caller, DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<AttendanceEntryDto> GetAsync(Caller caller, Guid id, CancellationToken ct);
    Task<AttendanceEntryDto> CreateAsync(Caller caller, SaveAttendanceEntryRequest request, CancellationToken ct);
    Task<AttendanceEntryDto> UpdateAsync(Caller caller, Guid id, SaveAttendanceEntryRequest request, CancellationToken ct);
    Task DeleteAsync(Caller caller, Guid id, CancellationToken ct);
    Task<IReadOnlyList<AttendanceEntryDto>> ListPendingAsync(Caller caller, CancellationToken ct);
    Task<AttendanceEntryDto> ApproveAsync(Caller caller, Guid id, ReviewAttendanceRequest request, CancellationToken ct);
    Task<AttendanceEntryDto> RejectAsync(Caller caller, Guid id, ReviewAttendanceRequest request, CancellationToken ct);
    Task<ProjectAttendanceDto> GetProjectAttendanceAsync(Caller caller, string projectCode, string? period, DateOnly? date, CancellationToken ct);
}
