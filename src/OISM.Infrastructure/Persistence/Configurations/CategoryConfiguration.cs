using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Catalog;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", t =>
        {
            t.HasCheckConstraint("CK_Categories_NotSelfParent", "\"ParentId\" IS NULL OR \"ParentId\" <> \"Id\"");
        });

        builder.HasKey(c => c.Id);

        builder.HasAlternateKey(c => new { c.TenantId, c.Id })
            .HasName("AK_Categories_TenantId_Id");

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.Property(c => c.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(c => new { c.TenantId, c.Code })
            .IsUnique()
            .HasDatabaseName("UX_Categories_TenantId_Code");

        builder.HasIndex(c => new { c.TenantId, c.ParentId })
            .HasDatabaseName("IX_Categories_TenantId_ParentId");

        builder.HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Parent)
            .WithMany(c => c.Children)
            .HasForeignKey(c => new { c.TenantId, c.ParentId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}