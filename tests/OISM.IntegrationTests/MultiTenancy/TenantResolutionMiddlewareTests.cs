using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using OISM.Application.Common.Constants;
using OISM.Infrastructure.MultiTenancy;
using OISM.WebApi.Middleware;

namespace OISM.IntegrationTests.MultiTenancy;

public sealed class TenantResolutionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithValidAuthenticatedTenantClaim_SetsTenantProvider()
    {
        var expectedTenantId = Guid.NewGuid();
        var provider = new TenantProvider();
        var nextCalled = false;

        var middleware = new TenantResolutionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(OismClaimTypes.TenantId, expectedTenantId.ToString()) },
                authenticationType: "Bearer"))
        };

        await middleware.InvokeAsync(context, provider);

        Assert.True(nextCalled);
        Assert.True(provider.HasTenant);
        Assert.Equal(expectedTenantId, provider.TenantId);
    }

    [Fact]
    public async Task InvokeAsync_WithMissingTenantClaimOnAuthenticatedUser_Returns401()
    {
        var provider = new TenantProvider();
        var nextCalled = false;

        var middleware = new TenantResolutionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
                authenticationType: "Bearer"))
        };
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context, provider);

        Assert.False(nextCalled);
        Assert.False(provider.HasTenant);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_UnauthenticatedRequest_IgnoresHeadersAndQuery()
    {
        var provider = new TenantProvider();
        var nextCalled = false;

        var middleware = new TenantResolutionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext();
        context.Request.Headers["X-Tenant-Id"] = Guid.NewGuid().ToString();
        context.Request.QueryString = new QueryString($"?tenantId={Guid.NewGuid()}");

        await middleware.InvokeAsync(context, provider);

        Assert.True(nextCalled);
        Assert.False(provider.HasTenant);
    }
}
