using OISM.Application.Inventory.DTOs;
using OISM.Domain.Inventory;

namespace OISM.Application.Inventory.Interfaces;

/// <summary>
/// Append-only repository for InventoryTransactions (FR-INV-01, NFR-SEC-03).
/// Intentionally exposes ONLY AppendAsync for writes; Update and Delete are strictly forbidden.
/// </summary>
public interface IInventoryLedgerRepository
{
    Task AppendAsync(InventoryTransaction transaction, CancellationToken cancellationToken = default);

    Task<PagedResult<InventoryLedgerItemDto>> GetPagedAsync(
        InventoryLedgerQuery query,
        bool includeUnitCost,
        IReadOnlyCollection<Guid>? allowedBranchIds = null,
        CancellationToken cancellationToken = default);
}