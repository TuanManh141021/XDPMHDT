using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Features.Catalog.Categories;
using OISM.WebApi.Authorization;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/categories")]
[Authorize(Policy = PolicyNames.AllAuthenticated)]
public class CategoriesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool includeInactive = false,
        [FromQuery] bool asTree = false,
        CancellationToken ct = default)
        => Ok(await mediator.Send(new GetCategoriesQuery(includeInactive, asTree), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await mediator.Send(new GetCategoryByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest body, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateCategoryCommand(body.Code, body.Name, body.ParentId, body.Description, GetCurrentUserId()), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new UpdateCategoryCommand(id, body.Name, body.ParentId, body.Description), ct));

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PolicyNames.OwnerOrStaff)]
    public async Task<IActionResult> ToggleStatus(Guid id, [FromBody] ToggleStatusRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleCategoryStatusCommand(id, body.IsActive), ct));

    private Guid? GetCurrentUserId()
        => Guid.TryParse(
            User.FindFirstValue(OismClaimTypes.UserId) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            out var uid) ? uid : null;
}

public record CreateCategoryRequest(string Code, string Name, Guid? ParentId = null, string? Description = null);
public record UpdateCategoryRequest(string Name, Guid? ParentId = null, string? Description = null);
public record ToggleStatusRequest(bool IsActive);