using Alms.Leaves.Application.DTOs;

namespace Alms.Leaves.Application.Interfaces;

public interface ILeaveCreditService
{
    /// <summary>
    /// Credits every employee for <paramref name="year"/>/<paramref name="month"/> by grade, once.
    /// Safe to run repeatedly and on several instances.
    /// </summary>
    Task<CreditRunResultDto> RunAsync(int year, int month, CancellationToken ct);
}
