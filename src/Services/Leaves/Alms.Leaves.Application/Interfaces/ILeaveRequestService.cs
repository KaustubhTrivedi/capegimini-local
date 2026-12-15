using Alms.Leaves.Application.DTOs;

namespace Alms.Leaves.Application.Interfaces;

public interface ILeaveRequestService
{
    Task<IReadOnlyList<LeaveRequestDto>> ListMineAsync(LeaveActor actor, CancellationToken ct);
    Task<LeaveRequestDto> GetAsync(LeaveActor actor, Guid id, CancellationToken ct);
    Task<LeaveRequestDto> CreateAsync(LeaveActor actor, SaveLeaveRequestRequest request, CancellationToken ct);
    Task<LeaveRequestDto> UpdateAsync(LeaveActor actor, Guid id, SaveLeaveRequestRequest request, CancellationToken ct);
    Task CancelAsync(LeaveActor actor, Guid id, CancellationToken ct);
    Task<LeaveBalanceDto> GetBalanceAsync(LeaveActor actor, CancellationToken ct);
    Task<IReadOnlyList<LeaveRequestDto>> ListPendingAsync(LeaveActor actor, CancellationToken ct);
    Task<LeaveRequestDto> ApproveAsync(LeaveActor actor, Guid id, string? comment, CancellationToken ct);
    Task<LeaveRequestDto> RejectAsync(LeaveActor actor, Guid id, string? comment, CancellationToken ct);
    Task<LeaveSummaryDto> GetSummaryAsync(LeaveActor actor, Guid? employeeId, int? year, int? month,
        DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<LeaveCheckDto> CheckAsync(Guid employeeId, DateOnly date, CancellationToken ct);
}
