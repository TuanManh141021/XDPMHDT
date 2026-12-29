using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OISM.Domain.Auth;

namespace OISM.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", t =>
        {
            t.HasCheckConstraint(
                "CK_Users_Role",
                "\"Role\" IN ('Owner', 'Staff', 'Cashier')");
        });

        builder.HasKey(u => u.Id);

        builder.HasAlternateKey(u => new { u.TenantId, u.Id })
            .HasName("AK_Users_TenantId_Id");

        builder.Property(u => u.TenantId).IsRequired();

        builder.Property(u => u.Email)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(u => u.Phone)
            .HasMaxLength(32);

        builder.Property(u => u.PasswordHash)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.FullName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(u => u.FailedLoginCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(u => u.LockoutEnd)
            .HasColumnType("timestamptz");

        builder.Property(u => u.CreatedAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique()
            .HasDatabaseName("UX_Users_TenantId_Email");

        builder.HasIndex(u => new { u.TenantId, u.Phone })
            .IsUnique()
            .HasFilter("\"Phone\" IS NOT NULL AND \"Phone\" <> ''")
            .HasDatabaseName("UX_Users_TenantId_Phone_NotEmpty");

        builder.HasOne(u => u.Tenant)
            .WithMany()
            .HasForeignKey(u => u.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}