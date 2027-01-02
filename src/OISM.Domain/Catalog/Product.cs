using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Catalog;

public class Product : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? DefaultSupplierId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Unit { get; private set; } = string.Empty;
    public bool HasVariants { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant Tenant { get; private set; } = null!;
    public Category Category { get; private set; } = null!;
    public Brand? Brand { get; private set; }
    public Supplier? DefaultSupplier { get; private set; }
    public ICollection<ProductVariant> Variants { get; private set; } = new List<ProductVariant>();

    private Product() { }

    public Product(
        Guid tenantId,
        Guid categoryId,
        string code,
        string name,
        string unit,
        bool hasVariants,
        Guid? brandId = null,
        Guid? defaultSupplierId = null,
        string? description = null,
        Guid? createdBy = null)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId is required.", nameof(categoryId));
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Product code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("Unit is required.", nameof(unit));

        TenantId = tenantId;
        CategoryId = categoryId;
        BrandId = brandId;
        DefaultSupplierId = defaultSupplierId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Unit = unit.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        HasVariants = hasVariants;
        IsActive = true;
        CreatedBy = createdBy;
    }

    public void Update(
        Guid categoryId,
        Guid? brandId,
        Guid? defaultSupplierId,
        string name,
        string unit,
        string? description)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId is required.", nameof(categoryId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("Unit is required.", nameof(unit));

        CategoryId = categoryId;
        BrandId = brandId;
        DefaultSupplierId = defaultSupplierId;
        Name = name.Trim();
        Unit = unit.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void MarkHasVariants() => HasVariants = true;

    public void SetActive(bool isActive) => IsActive = isActive;
}