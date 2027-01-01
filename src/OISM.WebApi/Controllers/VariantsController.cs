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
[Route("api/v1/variants")]
[Authorize(Policy = PolicyNames.AllAuthenticated)]
public class VariantsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? productId = null,
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await mediator.Send(
            new GetVariantsQuery(productId, keyword, includeInactive, page, pageSize, IncludeAvgCost: IsOwner()), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await mediator.Send(new GetVariantByIdQuery(id, IncludeAvgCost: IsOwner()), ct));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> UpdateInfo(Guid id, [FromBody] UpdateVariantInfoRequest body, CancellationToken ct)
        => Ok(await mediator.Send(
            new UpdateVariantInfoCommand(id, body.VariantName, body.AttributesJson, body.Barcode, body.BarcodeFormat, IncludeAvgCost: IsOwner()),
            ct));

    [HttpPatch("{id:guid}/pricing")]
    [Authorize(Policy = PolicyNames.OwnerOnly)]
    public async Task<IActionResult> UpdatePricing(Guid id, [FromBody] UpdateVariantPricingRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new UpdateVariantPricingCommand(id, body.RetailPrice, body.WholesalePrice), ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> ToggleStatus(Guid id, [FromBody] ToggleStatusRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleVariantStatusCommand(id, body.IsActive, IncludeAvgCost: IsOwner()), ct));

    [HttpPost("{id:guid}/barcode/generate")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> GenerateBarcode(Guid id, [FromBody] GenerateBarcodeRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new GenerateVariantBarcodeCommand(id, body.Format, body.Overwrite, IncludeAvgCost: IsOwner()), ct));

    private bool IsOwner()
        => string.Equals(User.FindFirstValue(OismClaimTypes.Role), nameof(UserRole.Owner), StringComparison.OrdinalIgnoreCase);
}

public record UpdateVariantInfoRequest(
    string VariantName,
    string? AttributesJson = null,
    string? Barcode = null,
    string? BarcodeFormat = null);

public record UpdateVariantPricingRequest(decimal RetailPrice, decimal WholesalePrice);
public record GenerateBarcodeRequest(string Format, bool Overwrite = false);