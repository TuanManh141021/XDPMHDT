using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Features.Catalog.Suppliers;
using OISM.WebApi.Authorization;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/suppliers")]
[Authorize(Policy = PolicyNames.AllAuthenticated)]
public class SuppliersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await mediator.Send(new GetSuppliersQuery(keyword, includeInactive, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await mediator.Send(new GetSupplierByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Create([FromBody] CreateSupplierRequest body, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateSupplierCommand(
                body.Code, body.Name, body.Phone, body.Email, body.Address, body.TaxCode, GetCurrentUserId()), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSupplierRequest body, CancellationToken ct)
        => Ok(await mediator.Send(
            new UpdateSupplierCommand(id, body.Name, body.Phone, body.Email, body.Address, body.TaxCode), ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> ToggleStatus(Guid id, [FromBody] ToggleStatusRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleSupplierStatusCommand(id, body.IsActive), ct));

    private Guid? GetCurrentUserId()
        => Guid.TryParse(
            User.FindFirstValue(OismClaimTypes.UserId) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            out var uid) ? uid : null;
}

public record CreateSupplierRequest(
    string Code, string Name, string? Phone = null, string? Email = null, string? Address = null, string? TaxCode = null);
public record UpdateSupplierRequest(
    string Name, string? Phone = null, string? Email = null, string? Address = null, string? TaxCode = null);