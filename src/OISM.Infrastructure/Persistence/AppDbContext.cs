using System.Reflection;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;
using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Infrastructure.Persistence;

public class AppDbContext : DbContext, IUnitOfWork
{
    private readonly ITenantProvider _tenantProvider;

    // Tránh gọi Nullable<Guid>.Value trong expression tree vì EF Core đánh giá tham số trước khi chạy SQL
    private Guid CurrentTenantIdOrEmpty => _tenantProvider.TenantId ?? Guid.Empty;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ITenantProvider tenantProvider) : base(options)
    {
        _tenantProvider = tenantProvider;
    }

    // Core Schema Entities (Sprint 1 — OISM-19 & OISM-20)
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var applyFilterMethod = typeof(AppDbContext)
            .GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                applyFilterMethod
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(this, new object[] { modelBuilder });
            }
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        // Fail-Closed: không có TenantId (Guid.Empty) sẽ luôn trả về 0 dòng trừ khi gọi IgnoreQueryFilters()
        modelBuilder.Entity<TEntity>()
            .HasQueryFilter(e => CurrentTenantIdOrEmpty != Guid.Empty && e.TenantId == CurrentTenantIdOrEmpty);
    }
}