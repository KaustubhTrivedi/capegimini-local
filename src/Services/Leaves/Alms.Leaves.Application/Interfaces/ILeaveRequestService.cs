using Alms.Leaves.Application.DTOs;

namespace Alms.Leaves.Application.Interfaces;

public interface ILeaveRequestService
{
    Task<IReadOnlyList<LeaveRequestDto>> ListAsync(CancellationToken ct);
    Task<LeaveRequestDto> GetAsync(Guid id, CancellationToken ct);
    Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestRequest request, CancellationToken ct);
}
