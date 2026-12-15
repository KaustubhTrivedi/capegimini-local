using Alms.Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alms.Attendance.Infrastructure.Data.Configurations;

internal sealed class AttendanceEntryConfiguration : IEntityTypeConfiguration<AttendanceEntry>
{
    public void Configure(EntityTypeBuilder<AttendanceEntry> builder)
    {
        builder.ToTable("AttendanceEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProjectCode).HasMaxLength(AttendanceEntry.ProjectCodeMaxLength).IsRequired();
        builder.Property(x => x.Hours).HasPrecision(4, 2);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReviewComment).HasMaxLength(AttendanceEntry.CommentMaxLength);
        builder.Ignore(x => x.IsAutoApproved);

        // One entry per employee, project code and date (SQL Server's default collation compares codes case-insensitively).
        builder.HasIndex(x => new { x.EmployeeId, x.ProjectCode, x.Date }).IsUnique();
        // Project attendance reports and pending lists.
        builder.HasIndex(x => new { x.ProjectCode, x.Date });
        builder.HasIndex(x => x.Status);
    }
}
