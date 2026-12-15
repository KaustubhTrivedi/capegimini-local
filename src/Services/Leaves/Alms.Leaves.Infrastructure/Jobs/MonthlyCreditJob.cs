using Alms.Leaves.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Alms.Leaves.Infrastructure.Jobs;

/// <summary>
/// Credits the current month's leave on startup and then just after every UTC midnight, so the credit
/// lands on the 1st and is still applied later if the service was down that day. A failed run (for
/// example Employees not up yet) is retried after <see cref="RetryDelay"/>. Calls Employees with the
/// System token (no HTTP request in scope).
/// </summary>
internal sealed class MonthlyCreditJob(IServiceScopeFactory scopes, TimeProvider time, ILogger<MonthlyCreditJob> logger)
    : BackgroundService
{
    public static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = time.GetUtcNow();
            TimeSpan delay;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var credits = scope.ServiceProvider.GetRequiredService<ILeaveCreditService>();
                var result = await credits.RunAsync(now.Year, now.Month, stoppingToken);
                logger.LogInformation("Leave credit {Year}-{Month:00}: {Credited} credited, {Already} already credited, {Skipped} skipped",
                    result.Year, result.Month, result.Credited, result.AlreadyCredited, result.Skipped.Count);
                foreach (var skip in result.Skipped)
                    logger.LogWarning("No leave credit for employee {EmployeeCode} ({EmployeeId}), grade '{Grade}': {Reason}",
                        skip.EmployeeCode, skip.EmployeeId, skip.Grade, skip.Reason);
                delay = now.Date.AddDays(1).AddMinutes(1) - now.UtcDateTime;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Leave credit run failed; retrying in {Delay}", RetryDelay);
                delay = RetryDelay;
            }

            try
            {
                await Task.Delay(delay, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
