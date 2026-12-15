using Alms.Leaves.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alms.Leaves.Infrastructure.Data;

public sealed class LeavesDbContext(DbContextOptions<LeavesDbContext> options) : DbContext(options)
{
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveCredit> LeaveCredits => Set<LeaveCredit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeavesDbContext).Assembly);
    }

    /// <summary>All DateTime values are UTC; datetime2 drops the kind, so restore it on read (JSON then ends in Z).</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
