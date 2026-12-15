using Alms.Leaves.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alms.Leaves.Infrastructure.Data.Configurations;

internal sealed class LeaveCreditConfiguration : IEntityTypeConfiguration<LeaveCredit>
{
    public void Configure(EntityTypeBuilder<LeaveCredit> builder)
    {
        builder.ToTable("LeaveCredits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Grade).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Days).HasPrecision(6, 2);
        // One credit per employee per month, however often or wherever the job runs.
        builder.HasIndex(x => new { x.EmployeeId, x.Year, x.Month }).IsUnique();
    }
}
