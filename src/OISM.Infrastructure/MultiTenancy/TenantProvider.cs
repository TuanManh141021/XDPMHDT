using OISM.Application.Common.Interfaces;

namespace OISM.Infrastructure.MultiTenancy;

/// <summary>
/// Scoped tenant context holder for HTTP requests (via TenantResolutionMiddleware)
/// and background scopes (Hangfire / Webhook via explicit SetTenant).
/// Returns Guid.Empty when HasTenant is false so EF Core Global Query Filter
/// parameter evaluation remains safe and fails closed (returns 0 rows).
/// </summary>
public sealed class TenantProvider : ITenantProvider
{
    private Guid? _tenantId;

    public Guid TenantId => _tenantId ?? Guid.Empty;
    public bool HasTenant => _tenantId.HasValue && _tenantId.Value != Guid.Empty;

    public void SetTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));

        _tenantId = tenantId;
    }
}