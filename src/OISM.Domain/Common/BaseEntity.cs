namespace OISM.Domain.Common;

/// <summary>
/// Base entity for business aggregates using UUID primary keys (OISM-12 / OISM-14 / OISM-15).
/// Note: Append-only InventoryTransaction uses long (bigint identity) instead of inheriting Guid Id.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedBy { get; protected set; }
}
