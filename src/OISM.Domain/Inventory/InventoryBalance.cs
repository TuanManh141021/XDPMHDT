using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Inventory;

/// <summary>
/// Materialized stock balance per (TenantId, BranchId, SkuId) for Pessimistic Locking (SELECT ... FOR UPDATE).
/// Enforces invariants: OnHand >= 0, Reserved >= 0, Reserved <= OnHand (OISM-12).
/// </summary>
public sealed class InventoryBalance : ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; private set; }
    public Guid SkuId { get; private set; }
    public decimal OnHand { get; private set; }
    public decimal Reserved { get; private set; }
    public int Version { get; private set; } = 1;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public Tenant Tenant { get; private set; } = null!;
    public Branch Branch { get; private set; } = null!;

    public decimal Available => OnHand - Reserved;

    private InventoryBalance() { }

    public InventoryBalance(Guid tenantId, Guid branchId, Guid skuId)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("BranchId is required.", nameof(branchId));

        if (skuId == Guid.Empty)
            throw new ArgumentException("SkuId is required.", nameof(skuId));

        TenantId = tenantId;
        BranchId = branchId;
        SkuId = skuId;
        OnHand = 0;
        Reserved = 0;
        Version = 1;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void IncreaseOnHand(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than 0.");

        OnHand += quantity;
        Touch();
    }

    public void DecreaseOnHand(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than 0.");

        if (Available < quantity)
            throw new InvalidOperationException(
                $"Insufficient available stock. Available={Available}, Requested={quantity}.");

        OnHand -= quantity;
        Touch();
    }

    public void Reserve(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than 0.");

        if (Available < quantity)
            throw new InvalidOperationException(
                $"Insufficient available stock to reserve. Available={Available}, Requested={quantity}.");

        Reserved += quantity;
        Touch();
    }

    public void ReleaseReservation(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than 0.");

        if (Reserved < quantity)
            throw new InvalidOperationException(
                $"Cannot release more than reserved stock. Reserved={Reserved}, Requested={quantity}.");

        Reserved -= quantity;
        Touch();
    }

    public void ConfirmReserved(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than 0.");

        if (Reserved < quantity || OnHand < quantity)
            throw new InvalidOperationException(
                $"Invalid state to confirm reserved stock. OnHand={OnHand}, Reserved={Reserved}, Requested={quantity}.");

        Reserved -= quantity;
        OnHand -= quantity;
        Touch();
    }

    private void Touch()
    {
        Version++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}