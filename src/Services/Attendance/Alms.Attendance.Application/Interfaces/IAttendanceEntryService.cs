using Alms.Attendance.Application.DTOs;

namespace Alms.Attendance.Application.Interfaces;

public interface IAttendanceEntryService
{
    Task<IReadOnlyList<AttendanceEntryDto>> ListAsync(CancellationToken ct);
    Task<AttendanceEntryDto> GetAsync(Guid id, CancellationToken ct);
    Task<AttendanceEntryDto> CreateAsync(CreateAttendanceEntryRequest request, CancellationToken ct);
}
