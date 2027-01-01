using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Catalog;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");

        builder.HasKey(s => s.Id);

        builder.HasAlternateKey(s => new { s.TenantId, s.Id })
            .HasName("AK_Suppliers_TenantId_Id");

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(50).IsRequired();
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Phone).HasMaxLength(32);
        builder.Property(s => s.Email).HasMaxLength(255);
        builder.Property(s => s.Address).HasMaxLength(500);
        builder.Property(s => s.TaxCode).HasMaxLength(50);
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(s => new { s.TenantId, s.Code })
            .IsUnique()
            .HasDatabaseName("UX_Suppliers_TenantId_Code");

        builder.HasIndex(s => new { s.TenantId, s.Name })
            .HasDatabaseName("IX_Suppliers_TenantId_Name");

        builder.HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}