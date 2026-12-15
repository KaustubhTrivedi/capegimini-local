namespace Alms.Leaves.Application.DTOs;

public sealed record SkippedCreditDto(Guid EmployeeId, string EmployeeCode, string? Grade, string Reason);
