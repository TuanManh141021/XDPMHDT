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

        // OISM-12 Review Note: IgnoreQueryFilters khi AccessToken đã hết hạn, xác thực bằng hash duy nhất
        var stored = await db.RefreshTokens.IgnoreQueryFilters()
            .Include(rt => rt.User)
            .Include(rt => rt.Tenant)
            .FirstOrDefaultAsync(rt => rt.TokenHash == incomingHash, ct);

        if (stored is null || !stored.IsActive(utcNow) || !stored.User.IsActive || !stored.Tenant.IsActive)
            throw new UnauthorizedAccessException("AUTH_TOKEN_EXPIRED");

        // Gán TenantId vào scoped ITenantProvider để TenantSaveChangesInterceptor cho phép thu hồi & cấp token mới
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

        var (accessToken, expiresInSeconds) = jwtGenerator.GenerateAccessToken(stored.User);

        return new AuthTokenResponse(
            accessToken,
            expiresInSeconds,
            newRawRefresh,
            new UserSummaryDto(stored.User.Id, stored.User.TenantId, stored.User.FullName, stored.User.Role.ToString()));
    }
}