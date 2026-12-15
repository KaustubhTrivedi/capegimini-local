using Alms.Leaves.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alms.Leaves.Infrastructure.Data.Configurations;

internal sealed class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LeaveType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(LeaveRequest.ReasonMaxLength).IsRequired();
        builder.Property(x => x.ReviewedBy).HasMaxLength(LeaveRequest.ReviewerMaxLength);
        builder.Property(x => x.ReviewComment).HasMaxLength(LeaveRequest.CommentMaxLength);
        builder.Ignore(x => x.IsActive);
        // Optimistic concurrency: two reviewers approving at once cannot both succeed.
        builder.Property<byte[]>("RowVersion").IsRowVersion();
        builder.HasIndex(x => new { x.EmployeeId, x.StartDate });
        builder.HasIndex(x => x.Status);
    }
}
