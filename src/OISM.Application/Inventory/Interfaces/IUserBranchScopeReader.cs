namespace OISM.Application.Inventory.Interfaces;

/// <summary>
/// Reads branch IDs assigned to a Staff/Cashier user under the current Tenant context (OISM-12).
/// </summary>
public interface IUserBranchScopeReader
{
    Task<IReadOnlyList<Guid>> GetAssignedBranchIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}