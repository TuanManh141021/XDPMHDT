using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;

namespace OISM.Application.Features.Auth.Commands;

public record RefreshTokenCommand(string RefreshToken) : IRequest<AuthTokenResponse>;

public class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshTokenCommandHandler(
    IApplicationDbContext db,
    ITenantProvider tenantProvider,
    IJwtTokenGenerator jwtGenerator) : IRequestHandler<RefreshTokenCommand, AuthTokenResponse>
{
    public async Task<AuthTokenResponse> Handle(RefreshTokenCommand req, CancellationToken ct)
    {
        var utcNow = DateTimeOffset.UtcNow;
        var incomingHash = jwtGenerator.HashRefreshToken(req.RefreshToken);

        var stored = await db.RefreshTokens.IgnoreQueryFilters()
            .Include(rt => rt.User)
            .Include(rt => rt.Tenant)
            .FirstOrDefaultAsync(rt => rt.TokenHash == incomingHash, ct);

        if (stored is null
            || !stored.IsActive(utcNow)
            || !stored.User.IsActive
            || stored.User.IsLockedOut(utcNow)
            || !stored.Tenant.IsActive)
        {
            throw new UnauthorizedAccessException("AUTH_TOKEN_EXPIRED");
        }

        tenantProvider.SetTenant(stored.TenantId);

        stored.Revoke(utcNow);

        var newRawRefresh = jwtGenerator.GenerateRefreshToken();
        var nextRefreshToken = new RefreshToken(
            tenantId: stored.TenantId,
            userId: stored.UserId,
            tokenHash: jwtGenerator.HashRefreshToken(newRawRefresh),
            expiresAt: jwtGenerator.GetRefreshTokenExpiryUtc(),
            createdBy: stored.UserId);

        db.RefreshTokens.Add(nextRefreshToken);
        await db.SaveChangesAsync(ct);

        var branchIds = await db.UserBranches
            .AsNoTracking()
            .Where(ub => ub.TenantId == stored.TenantId && ub.UserId == stored.UserId)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync(ct);

        var (accessToken, expiresInSeconds) = jwtGenerator.GenerateAccessToken(stored.User, branchIds);

        return new AuthTokenResponse(
            accessToken,
            expiresInSeconds,
            newRawRefresh,
            new UserSummaryDto(
                stored.User.Id,
                stored.User.TenantId,
                stored.User.FullName,
                stored.User.Role.ToString(),
                branchIds));
    }
}