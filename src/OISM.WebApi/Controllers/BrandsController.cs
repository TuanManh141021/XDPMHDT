using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Features.Catalog.Brands;
using OISM.WebApi.Authorization;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/brands")]
[Authorize(Policy = PolicyNames.AllAuthenticated)]
public class BrandsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(await mediator.Send(new GetBrandsQuery(includeInactive), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await mediator.Send(new GetBrandByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Create([FromBody] CreateBrandRequest body, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateBrandCommand(body.Code, body.Name, body.Description, GetCurrentUserId()), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBrandRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new UpdateBrandCommand(id, body.Name, body.Description), ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> ToggleStatus(Guid id, [FromBody] ToggleStatusRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleBrandStatusCommand(id, body.IsActive), ct));

    private Guid? GetCurrentUserId()
        => Guid.TryParse(
            User.FindFirstValue(OismClaimTypes.UserId) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            out var uid) ? uid : null;
}

public record CreateBrandRequest(string Code, string Name, string? Description = null);
public record UpdateBrandRequest(string Name, string? Description = null);