namespace OISM.Application.Common.Interfaces;

public interface ITenantProvider
{
    Guid? TenantId { get; }
    bool HasTenant { get; }
    Guid? UserId { get; }
    string? Role { get; }
    IReadOnlyCollection<Guid> BranchIds { get; }

    void SetContext(
        Guid tenantId,
        Guid? userId = null,
        string? role = null,
        IEnumerable<Guid>? branchIds = null);

    /// <summary>
    /// Creates an explicit tenant scope for non-HTTP workflows (Hangfire jobs, HMAC-verified webhooks,
    /// or initial tenant registration). Restores the previous tenant context on dispose.
    /// </summary>
    IDisposable BeginScope(Guid tenantId);
}
