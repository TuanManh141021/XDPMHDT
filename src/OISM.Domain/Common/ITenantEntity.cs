namespace OISM.Domain.Common;

/// <summary>
/// Marker interface for all tenant-scoped operational entities (NFR-TENANT-01, OISM-12).
/// EF Core Global Query Filters and TenantSaveChangesInterceptor will be wired in OISM-19.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
