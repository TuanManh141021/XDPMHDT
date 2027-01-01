using OISM.Domain.Inventory;

namespace OISM.Application.Inventory.Interfaces;

/// <summary>
/// Repository for InventoryBalances supporting idempotent initialization (ON CONFLICT DO NOTHING)
/// and Pessimistic Locking (SELECT ... FOR UPDATE) in deterministic (BranchId, SkuId) order (OISM-12).
/// </summary>
public interface IInventoryBalanceRepository
{
    Task EnsureExistsAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default);

    Task<InventoryBalance?> GetForUpdateAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<(Guid BranchId, Guid SkuId), InventoryBalance>> GetBatchForUpdateAsync(
        IEnumerable<(Guid BranchId, Guid SkuId)> keys,
        CancellationToken cancellationToken = default);

    Task<InventoryBalance?> GetAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default);
}