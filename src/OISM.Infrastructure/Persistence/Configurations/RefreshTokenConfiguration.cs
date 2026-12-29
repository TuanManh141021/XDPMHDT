using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Auth;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.TenantId).IsRequired();
        builder.Property(rt => rt.UserId).IsRequired();

        builder.Property(rt => rt.TokenHash)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(rt => rt.ExpiresAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(rt => rt.RevokedAt)
            .HasColumnType("timestamptz");

        builder.Property(rt => rt.CreatedAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(rt => new { rt.TenantId, rt.TokenHash })
            .IsUnique()
            .HasDatabaseName("UX_RefreshTokens_TenantId_TokenHash");

        builder.HasIndex(rt => new { rt.TenantId, rt.UserId })
            .HasDatabaseName("IX_RefreshTokens_TenantId_UserId");

        builder.HasOne(rt => rt.Tenant)
            .WithMany()
            .HasForeignKey(rt => rt.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => new { rt.TenantId, rt.UserId })
            .HasPrincipalKey(u => new { u.TenantId, u.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}