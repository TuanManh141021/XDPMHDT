using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Auth;

public class UserBranch : ITenantEntity
{
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public Guid TenantId { get; set; }

    public User User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Tenant Tenant { get; set; } = null!;
}
