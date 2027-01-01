using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Catalog;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");

        builder.HasKey(b => b.Id);

        builder.HasAlternateKey(b => new { b.TenantId, b.Id })
            .HasName("AK_Brands_TenantId_Id");

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.Code).HasMaxLength(50).IsRequired();
        builder.Property(b => b.Name).HasMaxLength(200).IsRequired();
        builder.Property(b => b.Description).HasMaxLength(500);
        builder.Property(b => b.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(b => new { b.TenantId, b.Code })
            .IsUnique()
            .HasDatabaseName("UX_Brands_TenantId_Code");

        builder.HasOne(b => b.Tenant)
            .WithMany()
            .HasForeignKey(b => b.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}