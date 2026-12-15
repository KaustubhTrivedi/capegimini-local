using Alms.SharedKernel;
using Alms.Attendance.Application.DTOs;
using Alms.Attendance.Application.Interfaces;
using Alms.Attendance.Domain.Entities;

namespace Alms.Attendance.Application.Services;

public sealed class AttendanceEntryService(IRepository<AttendanceEntry> repository) : IAttendanceEntryService
{
    public async Task<IReadOnlyList<AttendanceEntryDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<AttendanceEntryDto> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(AttendanceEntry), id);
        return ToDto(entity);
    }

    public async Task<AttendanceEntryDto> CreateAsync(CreateAttendanceEntryRequest request, CancellationToken ct)
    {
        var entity = AttendanceEntry.Create(request.EmployeeId, request.ProjectCode, request.Date, request.Hours);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static AttendanceEntryDto ToDto(AttendanceEntry entity) => new(entity.Id, entity.EmployeeId, entity.ProjectCode, entity.Date, entity.Hours, entity.Status);
}
