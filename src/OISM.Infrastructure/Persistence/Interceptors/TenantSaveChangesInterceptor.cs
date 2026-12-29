using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Common;

namespace OISM.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Enforces tenant isolation on all write operations (Added, Modified, Deleted)
/// for entities implementing ITenantEntity (OISM-12).
/// </summary>
public sealed class TenantSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly ITenantProvider _tenantProvider;

    public TenantSaveChangesInterceptor(ITenantProvider tenantProvider)
    {
        _tenantProvider = tenantProvider;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        EnforceTenantIsolation(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnforceTenantIsolation(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void EnforceTenantIsolation(DbContext? context)
    {
        if (context is null)
            return;

        var tenantEntries = context.ChangeTracker
            .Entries<ITenantEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        // Allow writing non-tenant root entities (e.g., creating a new Tenant during registration).
        if (tenantEntries.Count == 0)
            return;

        if (!_tenantProvider.HasTenant || _tenantProvider.TenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Tenant context is required to create, update, or delete tenant-scoped entities.");
        }

        var currentTenantId = _tenantProvider.TenantId;

        foreach (var entry in tenantEntries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.TenantId == Guid.Empty)
                    {
                        entry.Entity.TenantId = currentTenantId;
                    }
                    else if (entry.Entity.TenantId != currentTenantId)
                    {
                        throw new UnauthorizedAccessException(
                            "TenantId does not match the current tenant context.");
                    }
                    break;

                case EntityState.Modified:
                    var tenantIdProp = entry.Property(x => x.TenantId);
                    var originalTenantId = tenantIdProp.OriginalValue;

                    if (tenantIdProp.IsModified && entry.Entity.TenantId != originalTenantId)
                    {
                        throw new UnauthorizedAccessException(
                            "Changing TenantId on an existing entity is forbidden.");
                    }

                    if (originalTenantId != currentTenantId || entry.Entity.TenantId != currentTenantId)
                    {
                        throw new UnauthorizedAccessException(
                            "Cross-tenant modification is forbidden.");
                    }
                    break;

                case EntityState.Deleted:
                    var deletedOriginalTenantId = entry.Property(x => x.TenantId).OriginalValue;
                    if (deletedOriginalTenantId != currentTenantId)
                    {
                        throw new UnauthorizedAccessException(
                            "Cross-tenant deletion is forbidden.");
                    }
                    break;
            }
        }
    }
}