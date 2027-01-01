namespace OISM.Application.Common.Interfaces;

/// <summary>
/// Auto-initializes zero InventoryBalances rows (OnHand=0, Reserved=0) when SKUs or Branches are created.
/// Decoupled from BE-05 so it swaps cleanly to IInventoryBalanceRepository.EnsureExistsAsync after merge.
/// </summary>
public interface IInventoryBalanceInitializer
{
    Task EnsureZeroBalancesAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> branchIds,
        IReadOnlyCollection<Guid> skuIds,
        CancellationToken cancellationToken = default);
}