using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Common;

namespace OISM.Infrastructure.Persistence.Interceptors;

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
        EnforceTenantGuard(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnforceTenantGuard(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void EnforceTenantGuard(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var tenantEntries = context.ChangeTracker
            .Entries<ITenantEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (tenantEntries.Count == 0)
        {
            return;
        }

        var currentTenantId = _tenantProvider.TenantId;

        foreach (var entry in tenantEntries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (!currentTenantId.HasValue || currentTenantId.Value == Guid.Empty)
                    {
                        throw new UnauthorizedAccessException(
                            $"Cannot insert {entry.Entity.GetType().Name} without a valid TenantId context.");
                    }

                    if (entry.Entity.TenantId == Guid.Empty)
                    {
                        entry.Entity.TenantId = currentTenantId.Value;
                    }
                    else if (entry.Entity.TenantId != currentTenantId.Value)
                    {
                        throw new UnauthorizedAccessException(
                            $"TenantId on {entry.Entity.GetType().Name} does not match the current tenant context.");
                    }
                    break;

                case EntityState.Modified:
                    var tenantProp = entry.Property(x => x.TenantId);
                    if (tenantProp.IsModified && !Equals(tenantProp.OriginalValue, tenantProp.CurrentValue))
                    {
                        throw new UnauthorizedAccessException("Changing TenantId is prohibited.");
                    }

                    if (!currentTenantId.HasValue || entry.Entity.TenantId != currentTenantId.Value)
                    {
                        throw new UnauthorizedAccessException("Cross-tenant update is prohibited.");
                    }
                    break;

                case EntityState.Deleted:
                    if (!currentTenantId.HasValue || entry.Entity.TenantId != currentTenantId.Value)
                    {
                        throw new UnauthorizedAccessException("Cross-tenant delete is prohibited.");
                    }
                    break;
            }
        }
    }
}
