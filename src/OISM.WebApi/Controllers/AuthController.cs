using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Features.Auth.Commands;

namespace OISM.WebApi.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("register-tenant")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterTenant([FromBody] RegisterTenantCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return Created(string.Empty, result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest body, CancellationToken ct)
    {
        var sub = User.FindFirstValue(OismClaimTypes.UserId)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(sub, out var userId))
            return Unauthorized();

        await mediator.Send(new LogoutCommand(body.RefreshToken, userId), ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(OismClaimTypes.UserId)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var tenantId = User.FindFirstValue(OismClaimTypes.TenantId)
            ?? User.FindFirstValue(OismClaimTypes.TenantIdFallback);
        var role = User.FindFirstValue(OismClaimTypes.Role);

        var branchIds = User.FindAll(OismClaimTypes.BranchIds)
            .SelectMany(c =>
            {
                var raw = c.Value?.Trim();
                if (string.IsNullOrEmpty(raw))
                    return Array.Empty<Guid>();

                if (raw.StartsWith('['))
                {
                    try
                    {
                        return JsonSerializer.Deserialize<Guid[]>(raw) ?? Array.Empty<Guid>();
                    }
                    catch
                    {
                        return Array.Empty<Guid>();
                    }
                }

                return Guid.TryParse(raw, out var parsed) ? new[] { parsed } : Array.Empty<Guid>();
            })
            .Distinct()
            .ToList();

        return Ok(new { userId, tenantId, role, branchIds });
    }
}

public record LogoutRequest(string RefreshToken);