using Alms.Leaves.Domain;
using Microsoft.EntityFrameworkCore;

namespace Alms.Leaves.Infrastructure.Persistence;

public sealed class LeavesDbContext(DbContextOptions<LeavesDbContext> options) : DbContext(options)
{
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeavesDbContext).Assembly);
    }
}
