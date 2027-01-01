using OISM.Domain.Inventory;

namespace OISM.Application.Inventory.DTOs;

public sealed record InventoryLedgerQuery(
    Guid? BranchId = null,
    Guid? SkuId = null,
    InventoryTransactionType? Type = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    int Page = 1,
    int PageSize = 20);

public sealed record InventoryLedgerItemDto(
    long Id,
    Guid BranchId,
    Guid SkuId,
    string Type,
    string Reason,
    decimal Quantity,
    decimal? UnitCost,
    decimal BalanceAfter,
    string ReferenceType,
    string ReferenceId,
    Guid? CreatedBy,
    DateTimeOffset CreatedAt);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);