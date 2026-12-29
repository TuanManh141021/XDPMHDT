using OISM.Domain.Common;

namespace OISM.Domain.Tenants;

public class Branch : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public bool IsWarehouse { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant Tenant { get; private set; } = null!;

    private Branch() { }

    public Branch(
        Guid tenantId,
        string code,
        string name,
        string? address = null,
        bool isWarehouse = false,
        Guid? createdBy = null,
        string? phone = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Branch code is required.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Branch name is required.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        IsWarehouse = isWarehouse;
        IsActive = true;
        CreatedBy = createdBy;
    }

    public void Update(string name, string? address, bool isWarehouse, string? phone = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Branch name is required.", nameof(name));

        Name = name.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        IsWarehouse = isWarehouse;
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}