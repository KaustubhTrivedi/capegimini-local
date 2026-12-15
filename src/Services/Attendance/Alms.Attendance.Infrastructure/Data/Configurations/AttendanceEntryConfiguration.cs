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
        builder.Property(x => x.ProjectCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Hours).HasPrecision(4, 2);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
    }
}
