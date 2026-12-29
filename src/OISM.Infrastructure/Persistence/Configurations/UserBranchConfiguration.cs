using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Auth;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class UserBranchConfiguration : IEntityTypeConfiguration<UserBranch>
{
    public void Configure(EntityTypeBuilder<UserBranch> builder)
    {
        builder.ToTable("UserBranches");

        builder.HasKey(ub => new { ub.TenantId, ub.UserId, ub.BranchId });

        builder.Property(ub => ub.CreatedAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(ub => new { ub.TenantId, ub.BranchId })
            .HasDatabaseName("IX_UserBranches_TenantId_BranchId");

        builder.HasOne(ub => ub.Tenant)
            .WithMany()
            .HasForeignKey(ub => ub.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ub => ub.User)
            .WithMany(u => u.UserBranches)
            .HasForeignKey(ub => new { ub.TenantId, ub.UserId })
            .HasPrincipalKey(u => new { u.TenantId, u.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ub => ub.Branch)
            .WithMany()
            .HasForeignKey(ub => new { ub.TenantId, ub.BranchId })
            .HasPrincipalKey(b => new { b.TenantId, b.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}