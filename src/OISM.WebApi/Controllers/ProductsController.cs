using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Features.Catalog.Products;
using OISM.Domain.Auth;
using OISM.WebApi.Authorization;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/products")]
[Authorize(Policy = PolicyNames.AllAuthenticated)]
public class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? keyword = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] Guid? brandId = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await mediator.Send(new GetProductsQuery(keyword, categoryId, brandId, includeInactive, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await mediator.Send(new GetProductByIdQuery(id, IncludeAvgCost: IsOwner()), ct));

    [HttpPost]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest body, CancellationToken ct)
    {
        var isOwner = IsOwner();
        // OISM-17: Only Owner can set non-zero listed prices. Remove this block if Staff is allowed to input initial prices.
        if (!isOwner && body.Variants.Any(v => v.RetailPrice != 0m || v.WholesalePrice != 0m))
            return Forbid();

        var result = await mediator.Send(
            new CreateProductCommand(
                body.CategoryId,
                body.Code,
                body.Name,
                body.Unit,
                body.HasVariants,
                body.Variants,
                body.BrandId,
                body.DefaultSupplierId,
                body.Description,
                GetCurrentUserId(),
                IncludeAvgCost: isOwner),
            ct);

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest body, CancellationToken ct)
        => Ok(await mediator.Send(
            new UpdateProductCommand(
                id, body.CategoryId, body.Name, body.Unit, body.BrandId, body.DefaultSupplierId, body.Description,
                IncludeAvgCost: IsOwner()),
            ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> ToggleStatus(Guid id, [FromBody] ToggleStatusRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleProductStatusCommand(id, body.IsActive, IncludeAvgCost: IsOwner()), ct));

    [HttpPost("{productId:guid}/variants")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> AddVariant(Guid productId, [FromBody] CreateVariantRequest body, CancellationToken ct)
    {
        var isOwner = IsOwner();
        if (!isOwner && (body.RetailPrice != 0m || body.WholesalePrice != 0m))
            return Forbid();

        var result = await mediator.Send(
            new CreateVariantCommand(
                productId,
                body.SkuCode,
                body.VariantName,
                body.RetailPrice,
                body.WholesalePrice,
                body.Barcode,
                body.BarcodeFormat,
                body.AutoGenerateBarcode,
                body.AttributesJson,
                GetCurrentUserId(),
                IncludeAvgCost: isOwner),
            ct);

        return CreatedAtAction(nameof(VariantsController.GetById), "Variants", new { id = result.Id }, result);
    }

    private bool IsOwner()
        => string.Equals(User.FindFirstValue(OismClaimTypes.Role), nameof(UserRole.Owner), StringComparison.OrdinalIgnoreCase);

    private Guid? GetCurrentUserId()
        => Guid.TryParse(
            User.FindFirstValue(OismClaimTypes.UserId) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            out var uid) ? uid : null;
}

public record CreateProductRequest(
    Guid CategoryId,
    string Code,
    string Name,
    string Unit,
    bool HasVariants,
    IReadOnlyList<CreateVariantInput> Variants,
    Guid? BrandId = null,
    Guid? DefaultSupplierId = null,
    string? Description = null);

public record UpdateProductRequest(
    Guid CategoryId,
    string Name,
    string Unit,
    Guid? BrandId = null,
    Guid? DefaultSupplierId = null,
    string? Description = null);

public record CreateVariantRequest(
    string SkuCode,
    string VariantName,
    decimal RetailPrice,
    decimal WholesalePrice,
    string? Barcode = null,
    string? BarcodeFormat = null,
    bool AutoGenerateBarcode = false,
    string? AttributesJson = null);