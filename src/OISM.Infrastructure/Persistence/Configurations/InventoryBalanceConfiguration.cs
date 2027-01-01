using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Inventory;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class InventoryBalanceConfiguration : IEntityTypeConfiguration<InventoryBalance>
{
    public void Configure(EntityTypeBuilder<InventoryBalance> builder)
    {
        builder.ToTable("InventoryBalances", t =>
        {
            t.HasCheckConstraint(
                "ck_balance_non_negative",
                "\"OnHand\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"OnHand\"");
        });

        builder.HasKey(x => new { x.TenantId, x.BranchId, x.SkuId });

        builder.Property(x => x.OnHand)
            .HasColumnType("numeric(18,3)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.Reserved)
            .HasColumnType("numeric(18,3)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.Version)
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Ignore(x => x.Available);

        builder.HasIndex(x => new { x.TenantId, x.SkuId })
            .HasDatabaseName("IX_InventoryBalances_TenantId_SkuId");

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BranchId })
            .HasPrincipalKey(b => new { b.TenantId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}