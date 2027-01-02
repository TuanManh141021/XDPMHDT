using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Catalog;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.HasAlternateKey(p => new { p.TenantId, p.Id })
            .HasName("AK_Products_TenantId_Id");

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(255).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text");
        builder.Property(p => p.Unit).HasMaxLength(50).IsRequired();
        builder.Property(p => p.HasVariants).HasDefaultValue(false).IsRequired();
        builder.Property(p => p.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(p => new { p.TenantId, p.Code })
            .IsUnique()
            .HasDatabaseName("UX_Products_TenantId_Code");

        builder.HasIndex(p => new { p.TenantId, p.CategoryId })
            .HasDatabaseName("IX_Products_TenantId_CategoryId");

        builder.HasIndex(p => new { p.TenantId, p.BrandId })
            .HasDatabaseName("IX_Products_TenantId_BrandId");

        builder.HasIndex(p => new { p.TenantId, p.DefaultSupplierId })
            .HasDatabaseName("IX_Products_TenantId_DefaultSupplierId");

        builder.HasOne(p => p.Tenant)
            .WithMany()
            .HasForeignKey(p => p.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => new { p.TenantId, p.CategoryId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Brand)
            .WithMany()
            .HasForeignKey(p => new { p.TenantId, p.BrandId })
            .HasPrincipalKey(b => new { b.TenantId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.DefaultSupplier)
            .WithMany()
            .HasForeignKey(p => new { p.TenantId, p.DefaultSupplierId })
            .HasPrincipalKey(s => new { s.TenantId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}