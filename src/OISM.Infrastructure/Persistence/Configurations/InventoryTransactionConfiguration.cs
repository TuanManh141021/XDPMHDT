using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Inventory;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions", t =>
        {
            t.HasCheckConstraint(
                "CK_InventoryTransactions_Type",
                "\"Type\" IN ('IN', 'OUT')");

            t.HasCheckConstraint(
                "CK_InventoryTransactions_Reason",
                "\"Reason\" IN ('Purchase', 'Sale', 'Return', 'Transfer', 'Stocktake', 'Adjustment')");

            t.HasCheckConstraint(
                "CK_InventoryTransactions_Quantity_Positive",
                "\"Quantity\" > 0");

            t.HasCheckConstraint(
                "CK_InventoryTransactions_UnitCost_NonNegative",
                "\"UnitCost\" >= 0");

            t.HasCheckConstraint(
                "CK_InventoryTransactions_BalanceAfter_NonNegative",
                "\"BalanceAfter\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.SkuId).IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Quantity)
            .HasColumnType("numeric(18,3)")
            .IsRequired();

        builder.Property(x => x.UnitCost)
            .HasColumnType("numeric(18,4)")
            .IsRequired();

        builder.Property(x => x.BalanceAfter)
            .HasColumnType("numeric(18,3)")
            .IsRequired();

        builder.Property(x => x.ReferenceType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ReferenceId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("IX_InventoryTransactions_TenantId_CreatedAt");

        builder.HasIndex(x => new { x.TenantId, x.SkuId, x.BranchId, x.Id })
            .IsDescending(false, false, false, true)
            .HasDatabaseName("IX_InventoryTransactions_TenantId_SkuId_BranchId_Id_Desc");

        builder.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId })
            .HasDatabaseName("IX_InventoryTransactions_TenantId_Reference");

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