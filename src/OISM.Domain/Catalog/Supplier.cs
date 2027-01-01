using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Catalog;

public class Supplier : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? TaxCode { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant Tenant { get; private set; } = null!;

    private Supplier() { }

    public Supplier(
        Guid tenantId,
        string code,
        string name,
        string? phone = null,
        string? email = null,
        string? address = null,
        string? taxCode = null,
        Guid? createdBy = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Supplier code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Supplier name is required.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Phone = NormalizeOptional(phone);
        Email = NormalizeOptional(email)?.ToLowerInvariant();
        Address = NormalizeOptional(address);
        TaxCode = NormalizeOptional(taxCode);
        IsActive = true;
        CreatedBy = createdBy;
    }

    public void Update(string name, string? phone, string? email, string? address, string? taxCode)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Supplier name is required.", nameof(name));

        Name = name.Trim();
        Phone = NormalizeOptional(phone);
        Email = NormalizeOptional(email)?.ToLowerInvariant();
        Address = NormalizeOptional(address);
        TaxCode = NormalizeOptional(taxCode);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}