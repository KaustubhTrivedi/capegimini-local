namespace Alms.Leaves.Application.DTOs;

/// <param name="Credited">Employees credited by this run.</param>
/// <param name="AlreadyCredited">Employees that already had the credit for this month.</param>
/// <param name="Skipped">Employees not credited (unknown grade or repeated write conflicts).</param>
public sealed record CreditRunResultDto(
    int Year,
    int Month,
    int Credited,
    int AlreadyCredited,
    IReadOnlyList<SkippedCreditDto> Skipped);
