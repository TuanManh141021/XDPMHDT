using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Catalog;

/// <summary>
/// Sellable/stockable SKU entity. SkuId in InventoryBalances / InventoryTransactions references ProductVariant.Id.
/// Single products also have exactly 1 default ProductVariant row.
/// </summary>
public class ProductVariant : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ProductId { get; private set; }
    public string SkuCode { get; private set; } = string.Empty;
    public string? Barcode { get; private set; }
    public BarcodeType? BarcodeType { get; private set; }
    public string VariantName { get; private set; } = string.Empty;
    public string? AttributesJson { get; private set; }
    public decimal RetailPrice { get; private set; }
    public decimal WholesalePrice { get; private set; }
    public decimal AvgCost { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant Tenant { get; private set; } = null!;
    public Product Product { get; private set; } = null!;

    private ProductVariant() { }

    public ProductVariant(
        Guid tenantId,
        Guid productId,
        string skuCode,
        string variantName,
        decimal retailPrice,
        decimal wholesalePrice,
        string? barcode = null,
        BarcodeType? barcodeType = null,
        string? attributesJson = null,
        Guid? createdBy = null)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(skuCode))
            throw new ArgumentException("SkuCode is required.", nameof(skuCode));
        if (string.IsNullOrWhiteSpace(variantName))
            throw new ArgumentException("VariantName is required.", nameof(variantName));
        if (retailPrice < 0)
            throw new ArgumentException("RetailPrice cannot be negative.", nameof(retailPrice));
        if (wholesalePrice < 0)
            throw new ArgumentException("WholesalePrice cannot be negative.", nameof(wholesalePrice));

        TenantId = tenantId;
        ProductId = productId;
        SkuCode = skuCode.Trim().ToUpperInvariant();
        VariantName = variantName.Trim();
        RetailPrice = retailPrice;
        WholesalePrice = wholesalePrice;
        AvgCost = 0m; // Read-only in Catalog; updated only by Purchase WAC flow.
        AttributesJson = string.IsNullOrWhiteSpace(attributesJson) ? null : attributesJson.Trim();
        IsActive = true;
        CreatedBy = createdBy;

        ApplyBarcode(barcode, barcodeType);
    }

    public void UpdateInfo(
        string variantName,
        string? attributesJson,
        string? barcode,
        BarcodeType? barcodeType)
    {
        if (string.IsNullOrWhiteSpace(variantName))
            throw new ArgumentException("VariantName is required.", nameof(variantName));

        VariantName = variantName.Trim();
        AttributesJson = string.IsNullOrWhiteSpace(attributesJson) ? null : attributesJson.Trim();
        ApplyBarcode(barcode, barcodeType);
    }

    public void SetBarcode(string barcode, BarcodeType barcodeType)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            throw new ArgumentException("Barcode is required.", nameof(barcode));

        Barcode = barcode.Trim();
        BarcodeType = barcodeType;
    }

    public void UpdateListedPrices(decimal retailPrice, decimal wholesalePrice)
    {
        if (retailPrice < 0)
            throw new ArgumentException("RetailPrice cannot be negative.", nameof(retailPrice));
        if (wholesalePrice < 0)
            throw new ArgumentException("WholesalePrice cannot be negative.", nameof(wholesalePrice));

        RetailPrice = retailPrice;
        WholesalePrice = wholesalePrice;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    private void ApplyBarcode(string? barcode, BarcodeType? barcodeType)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            Barcode = null;
            BarcodeType = null;
            return;
        }

        Barcode = barcode.Trim();
        BarcodeType = barcodeType;
    }
}