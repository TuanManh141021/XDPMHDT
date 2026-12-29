using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Features.Branches.Commands;
using OISM.WebApi.Authorization;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/branches")]
[Authorize]
public class BranchesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(await mediator.Send(new GetBranchesQuery(includeInactive), ct));

    [HttpPost]
    [Authorize(Policy = PolicyNames.OwnerOnly)]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest body, CancellationToken ct)
    {
        Guid? createdBy = Guid.TryParse(
            User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue("user_id"),
            out var uid) ? uid : null;

        var result = await mediator.Send(
            new CreateBranchCommand(body.Code, body.Name, body.Address, body.IsWarehouse, createdBy),
            ct);

        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.OwnerOnly)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBranchRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new UpdateBranchCommand(id, body.Name, body.Address, body.IsWarehouse), ct));

    [HttpPatch("{id:guid}/visibility")]
    [Authorize(Policy = PolicyNames.OwnerOnly)]
    public async Task<IActionResult> ToggleVisibility(Guid id, [FromBody] ToggleVisibilityRequest body, CancellationToken ct)
        => Ok(await mediator.Send(new ToggleBranchVisibilityCommand(id, body.IsActive), ct));
}

public record CreateBranchRequest(string Code, string Name, string? Address, bool IsWarehouse = false);
public record UpdateBranchRequest(string Name, string? Address, bool IsWarehouse = false);
public record ToggleVisibilityRequest(bool IsActive);