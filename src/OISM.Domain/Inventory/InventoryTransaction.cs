using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Inventory;

/// <summary>
/// Strictly append-only Inventory Ledger entry (FR-INV-01, NFR-SEC-03, OISM-12).
/// Uses bigint identity PK (long) for monotonic ordering.
/// </summary>
public sealed class InventoryTransaction : ITenantEntity
{
    public long Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; private set; }
    public Guid SkuId { get; private set; }
    public InventoryTransactionType Type { get; private set; }
    public InventoryTransactionReason Reason { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public string ReferenceId { get; private set; } = string.Empty;
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public Tenant Tenant { get; private set; } = null!;
    public Branch Branch { get; private set; } = null!;

    private InventoryTransaction() { }

    public InventoryTransaction(
        Guid tenantId,
        Guid branchId,
        Guid skuId,
        InventoryTransactionType type,
        InventoryTransactionReason reason,
        decimal quantity,
        decimal unitCost,
        decimal balanceAfter,
        string referenceType,
        string referenceId,
        Guid? createdBy = null)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("BranchId is required.", nameof(branchId));

        if (skuId == Guid.Empty)
            throw new ArgumentException("SkuId is required.", nameof(skuId));

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be strictly greater than 0.");

        if (unitCost < 0)
            throw new ArgumentOutOfRangeException(nameof(unitCost), "UnitCost cannot be negative.");

        if (balanceAfter < 0)
            throw new ArgumentOutOfRangeException(nameof(balanceAfter), "BalanceAfter cannot be negative.");

        if (string.IsNullOrWhiteSpace(referenceType))
            throw new ArgumentException("ReferenceType is required.", nameof(referenceType));

        if (string.IsNullOrWhiteSpace(referenceId))
            throw new ArgumentException("ReferenceId is required.", nameof(referenceId));

        TenantId = tenantId;
        BranchId = branchId;
        SkuId = skuId;
        Type = type;
        Reason = reason;
        Quantity = quantity;
        UnitCost = unitCost;
        BalanceAfter = balanceAfter;
        ReferenceType = referenceType.Trim();
        ReferenceId = referenceId.Trim();
        CreatedBy = createdBy;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}