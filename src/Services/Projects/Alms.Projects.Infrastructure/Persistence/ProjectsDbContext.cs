using Alms.Projects.Domain;
using Microsoft.EntityFrameworkCore;

namespace Alms.Projects.Infrastructure.Persistence;

public sealed class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectAssignment> Assignments => Set<ProjectAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var assignments = modelBuilder.Entity<ProjectAssignment>();
        assignments.HasKey(a => new { a.ProjectId, a.EmployeeId });
        assignments.HasIndex(a => a.EmployeeId);
        assignments.HasOne<Project>().WithMany().HasForeignKey(a => a.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectsDbContext).Assembly);
    }
}
