namespace OISM.Application.Common.Constants;

/// <summary>
/// Standard JWT claim keys shared between OISM-19 (TenantResolutionMiddleware)
/// and OISM-20 (JWT Token Generator & RBAC policies).
/// </summary>
public static class OismClaimTypes
{
    public const string TenantId = "TenantId";
    public const string TenantIdFallback = "tenant_id";
    public const string UserId = "UserId";
    public const string Role = "Role";
    public const string BranchIds = "BranchIds";
}