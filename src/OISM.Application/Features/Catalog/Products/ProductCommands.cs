using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Application.Common.Models;
using OISM.Domain.Catalog;

namespace OISM.Application.Features.Catalog.Products;

public record ProductVariantDto(
    Guid Id,
    Guid ProductId,
    string SkuCode,
    string? Barcode,
    string? BarcodeType,
    string VariantName,
    string? AttributesJson,
    decimal RetailPrice,
    decimal WholesalePrice,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? AvgCost,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record ProductDetailDto(
    Guid Id,
    Guid CategoryId,
    Guid? BrandId,
    Guid? DefaultSupplierId,
    string Code,
    string Name,
    string? Description,
    string Unit,
    bool HasVariants,
    bool IsActive,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ProductVariantDto> Variants);

public record ProductListItemDto(
    Guid Id,
    Guid CategoryId,
    Guid? BrandId,
    Guid? DefaultSupplierId,
    string Code,
    string Name,
    string Unit,
    bool HasVariants,
    bool IsActive,
    int VariantCount,
    decimal MinRetailPrice,
    decimal MaxRetailPrice,
    string? DefaultSkuCode,
    string? DefaultBarcode,
    DateTimeOffset CreatedAt);

public record CreateVariantInput(
    string SkuCode,
    string? VariantName,
    decimal RetailPrice,
    decimal WholesalePrice,
    string? Barcode = null,
    string? BarcodeFormat = null,
    bool AutoGenerateBarcode = false,
    string? AttributesJson = null);

public record CreateProductCommand(
    Guid CategoryId,
    string Code,
    string Name,
    string Unit,
    bool HasVariants,
    IReadOnlyList<CreateVariantInput> Variants,
    Guid? BrandId = null,
    Guid? DefaultSupplierId = null,
    string? Description = null,
    Guid? CreatedBy = null,
    bool IncludeAvgCost = false) : IRequest<ProductDetailDto>;

public record UpdateProductCommand(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Unit,
    Guid? BrandId = null,
    Guid? DefaultSupplierId = null,
    string? Description = null,
    bool IncludeAvgCost = false) : IRequest<ProductDetailDto>;

public record ToggleProductStatusCommand(
    Guid Id,
    bool IsActive,
    bool IncludeAvgCost = false) : IRequest<ProductDetailDto>;

public record CreateVariantCommand(
    Guid ProductId,
    string SkuCode,
    string VariantName,
    decimal RetailPrice,
    decimal WholesalePrice,
    string? Barcode = null,
    string? BarcodeFormat = null,
    bool AutoGenerateBarcode = false,
    string? AttributesJson = null,
    Guid? CreatedBy = null,
    bool IncludeAvgCost = false) : IRequest<ProductVariantDto>;

public record UpdateVariantInfoCommand(
    Guid Id,
    string VariantName,
    string? AttributesJson = null,
    string? Barcode = null,
    string? BarcodeFormat = null,
    bool IncludeAvgCost = false) : IRequest<ProductVariantDto>;

public record UpdateVariantPricingCommand(
    Guid Id,
    decimal RetailPrice,
    decimal WholesalePrice) : IRequest<ProductVariantDto>;

public record ToggleVariantStatusCommand(
    Guid Id,
    bool IsActive,
    bool IncludeAvgCost = false) : IRequest<ProductVariantDto>;

public record GenerateVariantBarcodeCommand(
    Guid VariantId,
    string Format,
    bool Overwrite = false,
    bool IncludeAvgCost = false) : IRequest<ProductVariantDto>;

public record GetProductsQuery(
    string? Keyword = null,
    Guid? CategoryId = null,
    Guid? BrandId = null,
    bool IncludeInactive = false,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ProductListItemDto>>;

public record GetProductByIdQuery(Guid Id, bool IncludeAvgCost = false) : IRequest<ProductDetailDto>;

public record GetVariantsQuery(
    Guid? ProductId = null,
    string? Keyword = null,
    bool IncludeInactive = false,
    int Page = 1,
    int PageSize = 20,
    bool IncludeAvgCost = false) : IRequest<PagedResult<ProductVariantDto>>;

public record GetVariantByIdQuery(Guid Id, bool IncludeAvgCost = false) : IRequest<ProductVariantDto>;

internal static class CatalogValidationHelper
{
    public static bool BeValidJsonOrNull(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return true;

        try
        {
            using var _ = JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool BeValidBarcodeFormatOrNull(string? format)
        => string.IsNullOrWhiteSpace(format) || TryParseBarcodeFormat(format, out _);

    public static bool TryParseBarcodeFormat(string? format, out BarcodeType parsed)
    {
        parsed = default;
        switch (format?.Trim().ToUpperInvariant())
        {
            case "EAN13":
                parsed = BarcodeType.EAN13;
                return true;
            case "CODE128":
                parsed = BarcodeType.CODE128;
                return true;
            default:
                return false;
        }
    }
}

public class CreateVariantInputValidator : AbstractValidator<CreateVariantInput>
{
    public CreateVariantInputValidator()
    {
        RuleFor(x => x.SkuCode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.VariantName).MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.VariantName));
        RuleFor(x => x.RetailPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => !string.IsNullOrWhiteSpace(x.Barcode));
        RuleFor(x => x.BarcodeFormat)
            .Must(CatalogValidationHelper.BeValidBarcodeFormatOrNull)
            .WithMessage("BarcodeFormat chỉ chấp nhận 'EAN13' hoặc 'CODE128'.");
        RuleFor(x => x.AttributesJson)
            .Must(CatalogValidationHelper.BeValidJsonOrNull)
            .WithMessage("AttributesJson phải là chuỗi JSON hợp lệ.");
    }
}

public class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Variants).NotEmpty().WithMessage("Cần ít nhất 1 SKU (đơn hoặc biến thể).");
        RuleFor(x => x.Variants)
            .Must(v => v.Count == 1)
            .When(x => !x.HasVariants && x.Variants is not null)
            .WithMessage("Sản phẩm đơn (HasVariants=false) chỉ được có đúng 1 SKU mặc định.");
        RuleForEach(x => x.Variants)
            .SetValidator(new CreateVariantInputValidator())
            .When(x => x.Variants is not null);
    }
}

public class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(50);
    }
}

public class CreateVariantValidator : AbstractValidator<CreateVariantCommand>
{
    public CreateVariantValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.SkuCode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.VariantName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RetailPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => !string.IsNullOrWhiteSpace(x.Barcode));
        RuleFor(x => x.BarcodeFormat)
            .Must(CatalogValidationHelper.BeValidBarcodeFormatOrNull)
            .WithMessage("BarcodeFormat chỉ chấp nhận 'EAN13' hoặc 'CODE128'.");
        RuleFor(x => x.AttributesJson)
            .Must(CatalogValidationHelper.BeValidJsonOrNull)
            .WithMessage("AttributesJson phải là chuỗi JSON hợp lệ.");
    }
}

public class UpdateVariantInfoValidator : AbstractValidator<UpdateVariantInfoCommand>
{
    public UpdateVariantInfoValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.VariantName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => !string.IsNullOrWhiteSpace(x.Barcode));
        RuleFor(x => x.BarcodeFormat)
            .Must(CatalogValidationHelper.BeValidBarcodeFormatOrNull)
            .WithMessage("BarcodeFormat chỉ chấp nhận 'EAN13' hoặc 'CODE128'.");
        RuleFor(x => x.AttributesJson)
            .Must(CatalogValidationHelper.BeValidJsonOrNull)
            .WithMessage("AttributesJson phải là chuỗi JSON hợp lệ.");
    }
}

public class UpdateVariantPricingValidator : AbstractValidator<UpdateVariantPricingCommand>
{
    public UpdateVariantPricingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.RetailPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0);
    }
}

public class GenerateVariantBarcodeValidator : AbstractValidator<GenerateVariantBarcodeCommand>
{
    public GenerateVariantBarcodeValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Format)
            .NotEmpty()
            .Must(f => CatalogValidationHelper.TryParseBarcodeFormat(f, out _))
            .WithMessage("Format chỉ chấp nhận 'EAN13' hoặc 'CODE128'.");
    }
}

public class ProductHandlers(
    IApplicationDbContext db,
    ITenantProvider tenantProvider,
    IUnitOfWork unitOfWork,
    IBarcodeGenerator barcodeGenerator,
    IInventoryBalanceInitializer inventoryBalanceInitializer)
    : IRequestHandler<CreateProductCommand, ProductDetailDto>,
      IRequestHandler<UpdateProductCommand, ProductDetailDto>,
      IRequestHandler<ToggleProductStatusCommand, ProductDetailDto>,
      IRequestHandler<CreateVariantCommand, ProductVariantDto>,
      IRequestHandler<UpdateVariantInfoCommand, ProductVariantDto>,
      IRequestHandler<UpdateVariantPricingCommand, ProductVariantDto>,
      IRequestHandler<ToggleVariantStatusCommand, ProductVariantDto>,
      IRequestHandler<GenerateVariantBarcodeCommand, ProductVariantDto>,
      IRequestHandler<GetProductsQuery, PagedResult<ProductListItemDto>>,
      IRequestHandler<GetProductByIdQuery, ProductDetailDto>,
      IRequestHandler<GetVariantsQuery, PagedResult<ProductVariantDto>>,
      IRequestHandler<GetVariantByIdQuery, ProductVariantDto>
{
    public async Task<ProductDetailDto> Handle(CreateProductCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var productCode = req.Code.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Code == productCode, ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã sản phẩm đã tồn tại.");

        await EnsureReferencesExistAsync(req.CategoryId, req.BrandId, req.DefaultSupplierId, ct);

        var requestedSkuCodes = req.Variants.Select(v => v.SkuCode.Trim().ToUpperInvariant()).ToList();
        if (requestedSkuCodes.Distinct().Count() != requestedSkuCodes.Count)
            throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Danh sách biến thể có SkuCode bị trùng lặp.");

        if (await db.ProductVariants.AnyAsync(v => requestedSkuCodes.Contains(v.SkuCode), ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Một hoặc nhiều SkuCode đã tồn tại.");

        var product = new Product(
            tenantId: tenantProvider.TenantId,
            categoryId: req.CategoryId,
            code: productCode,
            name: req.Name,
            unit: req.Unit,
            hasVariants: req.HasVariants,
            brandId: req.BrandId,
            defaultSupplierId: req.DefaultSupplierId,
            description: req.Description,
            createdBy: req.CreatedBy);

        var reservedBarcodes = new HashSet<string>(StringComparer.Ordinal);
        var variants = new List<ProductVariant>(req.Variants.Count);

        foreach (var v in req.Variants)
        {
            var skuCode = v.SkuCode.Trim().ToUpperInvariant();
            var (barcode, barcodeType) = await ResolveBarcodeAsync(
                v.Barcode, v.BarcodeFormat, v.AutoGenerateBarcode, skuCode, reservedBarcodes, excludeVariantId: null, ct);

            var variantName = string.IsNullOrWhiteSpace(v.VariantName) ? product.Name : v.VariantName;
            variants.Add(new ProductVariant(
                tenantId: tenantProvider.TenantId,
                productId: product.Id,
                skuCode: skuCode,
                variantName: variantName,
                retailPrice: v.RetailPrice,
                wholesalePrice: v.WholesalePrice,
                barcode: barcode,
                barcodeType: barcodeType,
                attributesJson: v.AttributesJson,
                createdBy: req.CreatedBy));
        }

        await unitOfWork.BeginTransactionAsync(ct);
        try
        {
            db.Products.Add(product);
            db.ProductVariants.AddRange(variants);
            await unitOfWork.SaveChangesAsync(ct);

            var branchIds = await db.Branches
                .AsNoTracking()
                .Select(b => b.Id)
                .ToListAsync(ct);

            if (branchIds.Count > 0)
            {
                await inventoryBalanceInitializer.EnsureZeroBalancesAsync(
                    tenantProvider.TenantId,
                    branchIds,
                    variants.Select(x => x.Id).ToList(),
                    ct);
            }

            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }

        return ToDetailDto(product, variants, req.IncludeAvgCost);
    }

    public async Task<ProductDetailDto> Handle(UpdateProductCommand req, CancellationToken ct)
    {
        var product = await db.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy sản phẩm.");

        await EnsureReferencesExistAsync(req.CategoryId, req.BrandId, req.DefaultSupplierId, ct);

        product.Update(req.CategoryId, req.BrandId, req.DefaultSupplierId, req.Name, req.Unit, req.Description);
        await db.SaveChangesAsync(ct);

        return ToDetailDto(product, product.Variants.OrderBy(v => v.SkuCode).ToList(), req.IncludeAvgCost);
    }

    public async Task<ProductDetailDto> Handle(ToggleProductStatusCommand req, CancellationToken ct)
    {
        var product = await db.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy sản phẩm.");

        product.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);

        return ToDetailDto(product, product.Variants.OrderBy(v => v.SkuCode).ToList(), req.IncludeAvgCost);
    }

    public async Task<ProductVariantDto> Handle(CreateVariantCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var product = await db.Products
            .FirstOrDefaultAsync(p => p.Id == req.ProductId, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy sản phẩm.");

        var skuCode = req.SkuCode.Trim().ToUpperInvariant();
        if (await db.ProductVariants.AnyAsync(v => v.SkuCode == skuCode, ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: SkuCode đã tồn tại.");

        var (barcode, barcodeType) = await ResolveBarcodeAsync(
            req.Barcode, req.BarcodeFormat, req.AutoGenerateBarcode, skuCode,
            new HashSet<string>(StringComparer.Ordinal), excludeVariantId: null, ct);

        var variant = new ProductVariant(
            tenantId: tenantProvider.TenantId,
            productId: product.Id,
            skuCode: skuCode,
            variantName: req.VariantName,
            retailPrice: req.RetailPrice,
            wholesalePrice: req.WholesalePrice,
            barcode: barcode,
            barcodeType: barcodeType,
            attributesJson: req.AttributesJson,
            createdBy: req.CreatedBy);

        if (!product.HasVariants)
            product.MarkHasVariants();

        await unitOfWork.BeginTransactionAsync(ct);
        try
        {
            db.ProductVariants.Add(variant);
            await unitOfWork.SaveChangesAsync(ct);

            var branchIds = await db.Branches
                .AsNoTracking()
                .Select(b => b.Id)
                .ToListAsync(ct);

            if (branchIds.Count > 0)
            {
                await inventoryBalanceInitializer.EnsureZeroBalancesAsync(
                    tenantProvider.TenantId,
                    branchIds,
                    new[] { variant.Id },
                    ct);
            }

            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }

        return ToVariantDto(variant, req.IncludeAvgCost);
    }

    public async Task<ProductVariantDto> Handle(UpdateVariantInfoCommand req, CancellationToken ct)
    {
        var variant = await db.ProductVariants.FirstOrDefaultAsync(v => v.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy biến thể (SKU).");

        string? barcode;
        BarcodeType? barcodeType;

        if (req.Barcode is null)
        {
            // Keep existing barcode when client omits the field
            barcode = variant.Barcode;
            barcodeType = variant.BarcodeType;
        }
        else if (string.IsNullOrWhiteSpace(req.Barcode))
        {
            // Explicitly clear barcode when client passes ""
            barcode = null;
            barcodeType = null;
        }
        else
        {
            (barcode, barcodeType) = await ResolveBarcodeAsync(
                req.Barcode, req.BarcodeFormat, autoGenerate: false, variant.SkuCode,
                new HashSet<string>(StringComparer.Ordinal), excludeVariantId: variant.Id, ct);
        }

        variant.UpdateInfo(req.VariantName, req.AttributesJson, barcode, barcodeType);
        await db.SaveChangesAsync(ct);

        return ToVariantDto(variant, req.IncludeAvgCost);
    }

    public async Task<ProductVariantDto> Handle(UpdateVariantPricingCommand req, CancellationToken ct)
    {
        var variant = await db.ProductVariants.FirstOrDefaultAsync(v => v.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy biến thể (SKU).");

        variant.UpdateListedPrices(req.RetailPrice, req.WholesalePrice);
        await db.SaveChangesAsync(ct);

        // Endpoint is OwnerOnly -> always return AvgCost
        return ToVariantDto(variant, includeAvgCost: true);
    }

    public async Task<ProductVariantDto> Handle(ToggleVariantStatusCommand req, CancellationToken ct)
    {
        var variant = await db.ProductVariants.FirstOrDefaultAsync(v => v.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy biến thể (SKU).");

        variant.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);

        return ToVariantDto(variant, req.IncludeAvgCost);
    }

    public async Task<ProductVariantDto> Handle(GenerateVariantBarcodeCommand req, CancellationToken ct)
    {
        var variant = await db.ProductVariants.FirstOrDefaultAsync(v => v.Id == req.VariantId, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy biến thể (SKU).");

        if (!req.Overwrite && !string.IsNullOrWhiteSpace(variant.Barcode))
            throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: SKU đã có mã vạch. Truyền overwrite=true để sinh lại.");

        if (!CatalogValidationHelper.TryParseBarcodeFormat(req.Format, out var format))
            throw new ArgumentException("Format chỉ chấp nhận 'EAN13' hoặc 'CODE128'.", nameof(req.Format));

        var barcode = await GenerateUniqueBarcodeAsync(format, variant.SkuCode, new HashSet<string>(StringComparer.Ordinal), variant.Id, ct);

        variant.SetBarcode(barcode, format);
        await db.SaveChangesAsync(ct);

        return ToVariantDto(variant, req.IncludeAvgCost);
    }

    public async Task<PagedResult<ProductListItemDto>> Handle(GetProductsQuery req, CancellationToken ct)
    {
        var page = Math.Max(1, req.Page);
        var pageSize = Math.Clamp(req.PageSize, 1, 100);

        var query = db.Products.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(p => p.IsActive);
        if (req.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == req.CategoryId.Value);
        if (req.BrandId.HasValue)
            query = query.Where(p => p.BrandId == req.BrandId.Value);

        if (!string.IsNullOrWhiteSpace(req.Keyword))
        {
            var kw = req.Keyword.Trim().ToLower();
            query = query.Where(p =>
                p.Code.ToLower().Contains(kw) ||
                p.Name.ToLower().Contains(kw) ||
                p.Variants.Any(v =>
                    (req.IncludeInactive || v.IsActive) &&
                    (v.SkuCode.ToLower().Contains(kw) ||
                     (v.Barcode != null && v.Barcode.ToLower().Contains(kw)))));
        }

        var totalCount = await query.CountAsync(ct);
        var products = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.CategoryId,
                p.BrandId,
                p.DefaultSupplierId,
                p.Code,
                p.Name,
                p.Unit,
                p.HasVariants,
                p.IsActive,
                p.CreatedAt
            })
            .ToListAsync(ct);

        var productIds = products.Select(p => p.Id).ToList();
        var variantLookup = new Dictionary<Guid, List<(string SkuCode, string? Barcode, decimal RetailPrice)>>();

        if (productIds.Count > 0)
        {
            var variantQuery = db.ProductVariants
                .AsNoTracking()
                .Where(v => productIds.Contains(v.ProductId));

            if (!req.IncludeInactive)
                variantQuery = variantQuery.Where(v => v.IsActive);

            var variantsByProduct = await variantQuery
                .OrderBy(v => v.SkuCode)
                .Select(v => new { v.ProductId, v.SkuCode, v.Barcode, v.RetailPrice })
                .ToListAsync(ct);

            foreach (var group in variantsByProduct.GroupBy(v => v.ProductId))
            {
                variantLookup[group.Key] = group
                    .Select(v => (v.SkuCode, v.Barcode, v.RetailPrice))
                    .ToList();
            }
        }

        var items = products.Select(p =>
        {
            var vars = variantLookup.TryGetValue(p.Id, out var list) ? list : [];
            var hasVars = vars.Count > 0;
            return new ProductListItemDto(
                p.Id,
                p.CategoryId,
                p.BrandId,
                p.DefaultSupplierId,
                p.Code,
                p.Name,
                p.Unit,
                p.HasVariants,
                p.IsActive,
                vars.Count,
                hasVars ? vars.Min(x => x.RetailPrice) : 0m,
                hasVars ? vars.Max(x => x.RetailPrice) : 0m,
                hasVars ? vars[0].SkuCode : null,
                hasVars ? vars[0].Barcode : null,
                p.CreatedAt);
        }).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<ProductListItemDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<ProductDetailDto> Handle(GetProductByIdQuery req, CancellationToken ct)
    {
        var product = await db.Products
            .AsNoTracking()
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy sản phẩm.");

        return ToDetailDto(product, product.Variants.OrderBy(v => v.SkuCode).ToList(), req.IncludeAvgCost);
    }

    public async Task<PagedResult<ProductVariantDto>> Handle(GetVariantsQuery req, CancellationToken ct)
    {
        var page = Math.Max(1, req.Page);
        var pageSize = Math.Clamp(req.PageSize, 1, 100);

        var query = db.ProductVariants.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(v => v.IsActive);
        if (req.ProductId.HasValue)
            query = query.Where(v => v.ProductId == req.ProductId.Value);

        if (!string.IsNullOrWhiteSpace(req.Keyword))
        {
            var kw = req.Keyword.Trim().ToLower();
            query = query.Where(v =>
                v.SkuCode.ToLower().Contains(kw) ||
                v.VariantName.ToLower().Contains(kw) ||
                (v.Barcode != null && v.Barcode.ToLower().Contains(kw)));
        }

        var totalCount = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(v => v.SkuCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows.Select(v => ToVariantDto(v, req.IncludeAvgCost)).ToList();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<ProductVariantDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<ProductVariantDto> Handle(GetVariantByIdQuery req, CancellationToken ct)
    {
        var variant = await db.ProductVariants.AsNoTracking().FirstOrDefaultAsync(v => v.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy biến thể (SKU).");

        return ToVariantDto(variant, req.IncludeAvgCost);
    }

    private async Task EnsureReferencesExistAsync(
        Guid categoryId,
        Guid? brandId,
        Guid? defaultSupplierId,
        CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục.");

        if (brandId.HasValue && !await db.Brands.AnyAsync(b => b.Id == brandId.Value, ct))
            throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy thương hiệu.");

        if (defaultSupplierId.HasValue && !await db.Suppliers.AnyAsync(s => s.Id == defaultSupplierId.Value, ct))
            throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy nhà cung cấp.");
    }

    private async Task<(string? Barcode, BarcodeType? BarcodeType)> ResolveBarcodeAsync(
        string? rawBarcode,
        string? rawFormat,
        bool autoGenerate,
        string skuCode,
        HashSet<string> reservedInBatch,
        Guid? excludeVariantId,
        CancellationToken ct)
    {
        BarcodeType? parsedFormat = null;
        if (!string.IsNullOrWhiteSpace(rawFormat))
        {
            if (!CatalogValidationHelper.TryParseBarcodeFormat(rawFormat, out var f))
                throw new ArgumentException("BarcodeFormat chỉ chấp nhận 'EAN13' hoặc 'CODE128'.", nameof(rawFormat));

            parsedFormat = f;
        }

        if (!string.IsNullOrWhiteSpace(rawBarcode))
        {
            var normalized = rawBarcode.Trim();
            if (parsedFormat == BarcodeType.EAN13 && !barcodeGenerator.IsValidEan13(normalized))
                throw new ArgumentException("Barcode không đúng định dạng EAN-13 (sai độ dài hoặc check digit).");

            if (parsedFormat == BarcodeType.CODE128 && normalized.Any(ch => ch < 32 || ch > 126))
                throw new ArgumentException("Barcode Code128 chỉ chấp nhận ký tự ASCII in được (32..126).");

            if (!reservedInBatch.Add(normalized))
                throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Danh sách biến thể có Barcode bị trùng lặp.");

            var exists = await db.ProductVariants.AnyAsync(
                v => v.Barcode == normalized && (!excludeVariantId.HasValue || v.Id != excludeVariantId.Value), ct);
            if (exists)
                throw new InvalidOperationException($"DUPLICATE_RESOURCE: Barcode '{normalized}' đã tồn tại.");

            return (normalized, parsedFormat);
        }

        if (!autoGenerate)
            return (null, null);

        var targetFormat = parsedFormat ?? BarcodeType.EAN13;
        var generated = await GenerateUniqueBarcodeAsync(targetFormat, skuCode, reservedInBatch, excludeVariantId, ct);
        return (generated, targetFormat);
    }

    private async Task<string> GenerateUniqueBarcodeAsync(
        BarcodeType format,
        string skuCode,
        HashSet<string> reservedInBatch,
        Guid? excludeVariantId,
        CancellationToken ct)
    {
        if (format == BarcodeType.CODE128)
        {
            var code128 = barcodeGenerator.GenerateCode128(skuCode);
            var exists = reservedInBatch.Contains(code128) || await db.ProductVariants.AnyAsync(
                v => v.Barcode == code128 && (!excludeVariantId.HasValue || v.Id != excludeVariantId.Value), ct);

            if (exists)
                throw new InvalidOperationException($"DUPLICATE_RESOURCE: Mã Code128 '{code128}' đã tồn tại.");

            reservedInBatch.Add(code128);
            return code128;
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = barcodeGenerator.GenerateEan13();
            if (reservedInBatch.Contains(candidate))
                continue;

            var exists = await db.ProductVariants.AnyAsync(
                v => v.Barcode == candidate && (!excludeVariantId.HasValue || v.Id != excludeVariantId.Value), ct);
            if (!exists)
            {
                reservedInBatch.Add(candidate);
                return candidate;
            }
        }

        throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Không thể sinh mã EAN-13 duy nhất sau nhiều lần thử.");
    }

    private static ProductDetailDto ToDetailDto(Product p, IReadOnlyList<ProductVariant> variants, bool includeAvgCost) =>
        new(
            p.Id,
            p.CategoryId,
            p.BrandId,
            p.DefaultSupplierId,
            p.Code,
            p.Name,
            p.Description,
            p.Unit,
            p.HasVariants,
            p.IsActive,
            p.CreatedAt,
            variants.Select(v => ToVariantDto(v, includeAvgCost)).ToList());

    private static ProductVariantDto ToVariantDto(ProductVariant v, bool includeAvgCost) =>
        new(
            v.Id,
            v.ProductId,
            v.SkuCode,
            v.Barcode,
            v.BarcodeType?.ToString(),
            v.VariantName,
            v.AttributesJson,
            v.RetailPrice,
            v.WholesalePrice,
            includeAvgCost ? v.AvgCost : null,
            v.IsActive,
            v.CreatedAt);
}