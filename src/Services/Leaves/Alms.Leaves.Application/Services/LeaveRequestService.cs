using Alms.SharedKernel;
using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Application.Services;

public sealed class LeaveRequestService(IRepository<LeaveRequest> repository) : ILeaveRequestService
{
    public async Task<IReadOnlyList<LeaveRequestDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<LeaveRequestDto> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(LeaveRequest), id);
        return ToDto(entity);
    }

    public async Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestRequest request, CancellationToken ct)
    {
        var entity = LeaveRequest.Create(request.EmployeeId, request.LeaveType, request.StartDate, request.EndDate);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static LeaveRequestDto ToDto(LeaveRequest entity) => new(entity.Id, entity.EmployeeId, entity.LeaveType, entity.StartDate, entity.EndDate, entity.Status);
}
