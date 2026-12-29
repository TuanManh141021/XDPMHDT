using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Common.Interfaces;

namespace OISM.WebApi.Middleware;

/// <summary>
/// Extracts TenantId strictly from authenticated JWT claims and populates scoped ITenantProvider.
/// Never reads TenantId from HTTP headers, query string, or request body (OISM-12).
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantProvider tenantProvider)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var rawTenantId = context.User.FindFirst(OismClaimTypes.TenantId)?.Value
                ?? context.User.FindFirst(OismClaimTypes.TenantIdFallback)?.Value;

            if (!Guid.TryParse(rawTenantId, out var tenantId) || tenantId == Guid.Empty)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Invalid tenant claim",
                    Detail = "Authenticated token is missing a valid TenantId claim."
                };

                await context.Response.WriteAsJsonAsync(problem);
                return;
            }

            tenantProvider.SetTenant(tenantId);
        }

        await _next(context);
    }
}