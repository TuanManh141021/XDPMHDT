using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OISM.Domain.Inventory;

namespace OISM.Infrastructure.Persistence.Interceptors;

/// <summary>
/// EF Core defense-in-depth guard enforcing append-only rule on InventoryTransactions (NFR-SEC-03).
/// </summary>
public sealed class AppendOnlyLedgerInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        EnsureAppendOnly(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnsureAppendOnly(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void EnsureAppendOnly(DbContext? context)
    {
        if (context is null)
            return;

        var mutatedEntry = context.ChangeTracker
            .Entries<InventoryTransaction>()
            .FirstOrDefault(e => e.State is EntityState.Modified or EntityState.Deleted);

        if (mutatedEntry is not null)
        {
            throw new InvalidOperationException(
                $"InventoryTransactions is append-only. '{mutatedEntry.State}' operation is strictly prohibited.");
        }
    }
}