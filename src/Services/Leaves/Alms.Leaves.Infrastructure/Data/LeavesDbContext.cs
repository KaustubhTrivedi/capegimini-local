using Alms.Leaves.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alms.Leaves.Infrastructure.Data;

public sealed class LeavesDbContext(DbContextOptions<LeavesDbContext> options) : DbContext(options)
{
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeavesDbContext).Assembly);
    }
}
