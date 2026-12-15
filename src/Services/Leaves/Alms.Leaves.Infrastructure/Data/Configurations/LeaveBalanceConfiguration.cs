using Alms.Leaves.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alms.Leaves.Infrastructure.Data.Configurations;

internal sealed class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        builder.ToTable("LeaveBalances");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Available).HasPrecision(6, 2);
        builder.Property<byte[]>("RowVersion").IsRowVersion();
        builder.HasIndex(x => x.EmployeeId).IsUnique();
    }
}
