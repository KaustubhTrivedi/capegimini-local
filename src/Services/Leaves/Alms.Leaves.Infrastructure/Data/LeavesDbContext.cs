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
}
