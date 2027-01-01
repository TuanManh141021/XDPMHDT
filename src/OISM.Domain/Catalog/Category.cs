using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Catalog;

public class Category : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid? ParentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant Tenant { get; private set; } = null!;
    public Category? Parent { get; private set; }
    public ICollection<Category> Children { get; private set; } = new List<Category>();

    private Category() { }

    public Category(
        Guid tenantId,
        string code,
        string name,
        Guid? parentId = null,
        string? description = null,
        Guid? createdBy = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Category code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        ParentId = parentId;
        Description = NormalizeOptional(description);
        IsActive = true;
        CreatedBy = createdBy;
    }

    public void Update(string name, Guid? parentId, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.", nameof(name));
        if (parentId.HasValue && parentId.Value == Id)
            throw new ArgumentException("Category cannot be its own parent.", nameof(parentId));

        Name = name.Trim();
        ParentId = parentId;
        Description = NormalizeOptional(description);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}