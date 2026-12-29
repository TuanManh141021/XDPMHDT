using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Auth;

public class UserBranch : ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; private set; }
    public Guid BranchId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedBy { get; private set; }

    public Tenant Tenant { get; private set; } = null!;
    public User User { get; private set; } = null!;
    public Branch Branch { get; private set; } = null!;

    private UserBranch() { }

    public UserBranch(Guid tenantId, Guid userId, Guid branchId, Guid? createdBy = null)
    {
        TenantId = tenantId;
        UserId = userId;
        BranchId = branchId;
        CreatedAt = DateTimeOffset.UtcNow;
        CreatedBy = createdBy;
    }
}