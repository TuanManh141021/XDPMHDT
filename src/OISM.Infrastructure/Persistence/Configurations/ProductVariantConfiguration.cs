using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Catalog;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants", t =>
        {
            t.HasCheckConstraint("CK_ProductVariants_RetailPrice_NonNegative", "\"RetailPrice\" >= 0");
            t.HasCheckConstraint("CK_ProductVariants_WholesalePrice_NonNegative", "\"WholesalePrice\" >= 0");
            t.HasCheckConstraint("CK_ProductVariants_AvgCost_NonNegative", "\"AvgCost\" >= 0");
            t.HasCheckConstraint("CK_ProductVariants_BarcodeType", "\"BarcodeType\" IS NULL OR \"BarcodeType\" IN ('EAN13', 'CODE128')");
        });

        builder.HasKey(v => v.Id);

        // Referenced by BE-05 InventoryBalances / InventoryTransactions composite FK (TenantId, SkuId)
        builder.HasAlternateKey(v => new { v.TenantId, v.Id })
            .HasName("AK_ProductVariants_TenantId_Id");

        builder.Property(v => v.TenantId).IsRequired();
        builder.Property(v => v.SkuCode).HasMaxLength(64).IsRequired();
        builder.Property(v => v.Barcode).HasMaxLength(64);
        builder.Property(v => v.BarcodeType).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.VariantName).HasMaxLength(200).IsRequired();
        builder.Property(v => v.AttributesJson).HasColumnType("jsonb");
        builder.Property(v => v.RetailPrice).HasColumnType("numeric(18,2)").HasDefaultValue(0m).IsRequired();
        builder.Property(v => v.WholesalePrice).HasColumnType("numeric(18,2)").HasDefaultValue(0m).IsRequired();
        builder.Property(v => v.AvgCost).HasColumnType("numeric(18,4)").HasDefaultValue(0m).IsRequired();
        builder.Property(v => v.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(v => v.CreatedAt).HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(v => new { v.TenantId, v.SkuCode })
            .IsUnique()
            .HasDatabaseName("UX_ProductVariants_TenantId_SkuCode");

        // Partial UNIQUE index: allows multiple NULL / empty barcodes within the same tenant
        builder.HasIndex(v => new { v.TenantId, v.Barcode })
            .IsUnique()
            .HasDatabaseName("UX_ProductVariants_TenantId_Barcode_NotEmpty")
            .HasFilter("\"Barcode\" IS NOT NULL AND \"Barcode\" <> ''");

        builder.HasIndex(v => new { v.TenantId, v.ProductId })
            .HasDatabaseName("IX_ProductVariants_TenantId_ProductId");

        builder.HasOne(v => v.Tenant)
            .WithMany()
            .HasForeignKey(v => v.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(v => new { v.TenantId, v.ProductId })
            .HasPrincipalKey(p => new { p.TenantId, p.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}