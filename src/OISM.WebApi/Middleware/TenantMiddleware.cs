using System.Security.Claims;
using OISM.Application.Common.Interfaces;
using OISM.Infrastructure.Identity;

namespace OISM.WebApi.Middleware;

public sealed class TenantMiddleware
{
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantProvider tenantProvider)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantRaw = context.User.FindFirst(TenantProvider.TenantIdClaim)?.Value;
            if (Guid.TryParse(tenantRaw, out var tenantId) && tenantId != Guid.Empty)
            {
                var userRaw =
                    context.User.FindFirst(TenantProvider.UserIdClaim)?.Value
                    ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.User.FindFirst("sub")?.Value;

                Guid? userId = Guid.TryParse(userRaw, out var parsedUserId) && parsedUserId != Guid.Empty
                    ? parsedUserId
                    : null;

                var role =
                    context.User.FindFirst(TenantProvider.RoleClaim)?.Value
                    ?? context.User.FindFirst(ClaimTypes.Role)?.Value;

                var branchIds = TenantProvider.ParseBranchIds(context.User);

                tenantProvider.SetContext(tenantId, userId, role, branchIds);
            }
        }

        await _next(context);
    }
}
