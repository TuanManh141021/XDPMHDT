using Microsoft.EntityFrameworkCore;

namespace OISM.Infrastructure.Persistence;

/// <summary>
/// Primary EF Core DbContext for OISM (PostgreSQL 16, Shared DB + Shared Schema + TenantId).
/// DbSets, entity configurations, Global Query Filters and TenantSaveChangesInterceptor
/// will be completed in OISM-19.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatically discover IEntityTypeConfiguration<T> implementations in Persistence/Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
