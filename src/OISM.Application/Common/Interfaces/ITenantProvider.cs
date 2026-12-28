namespace OISM.Application.Common.Interfaces;

/// <summary>
/// Provides the current Tenant context for the active HTTP request or background job scope (OISM-12).
/// Full middleware and scoped implementation will be added in OISM-19.
/// </summary>
public interface ITenantProvider
{
    Guid TenantId { get; }
    bool HasTenant { get; }
    void SetTenant(Guid tenantId);
}
