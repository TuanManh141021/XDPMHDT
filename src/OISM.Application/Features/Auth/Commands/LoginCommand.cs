using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;

namespace OISM.Application.Features.Auth.Commands;

public record LoginCommand(string Identifier, string Password) : IRequest<AuthTokenResponse>;

public record AuthTokenResponse(
    string AccessToken,
    int ExpiresInSeconds,
    string RefreshToken,
    UserSummaryDto User);

public record UserSummaryDto(Guid UserId, Guid TenantId, string FullName, string Role);

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler(
    IApplicationDbContext db,
    ITenantProvider tenantProvider,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtGenerator) : IRequestHandler<LoginCommand, AuthTokenResponse>
{
    public async Task<AuthTokenResponse> Handle(LoginCommand req, CancellationToken ct)
    {
        var rawId = req.Identifier.Trim();
        var lowerId = rawId.ToLowerInvariant();

        // OISM-12 Review Note: IgnoreQueryFilters bắt buộc vì user chưa có JWT trước khi đăng nhập
        var user = await db.Users.IgnoreQueryFilters()
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(
                u => (u.Email == lowerId || (u.Phone != null && u.Phone == rawId))
                     && u.IsActive
                     && u.Tenant.IsActive,
                ct);

        if (user is null || !passwordHasher.Verify(req.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("AUTH_INVALID_CREDENTIALS");

        // Gán TenantId của user vừa xác thực để TenantSaveChangesInterceptor cho phép lưu RefreshToken
        tenantProvider.SetTenant(user.TenantId);

        var (accessToken, expiresInSeconds) = jwtGenerator.GenerateAccessToken(user);
        var rawRefreshToken = jwtGenerator.GenerateRefreshToken();

        var refreshToken = new RefreshToken(
            tenantId: user.TenantId,
            userId: user.Id,
            tokenHash: jwtGenerator.HashRefreshToken(rawRefreshToken),
            expiresAt: jwtGenerator.GetRefreshTokenExpiryUtc(),
            createdBy: user.Id);

        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync(ct);

        return new AuthTokenResponse(
            accessToken,
            expiresInSeconds,
            rawRefreshToken,
            new UserSummaryDto(user.Id, user.TenantId, user.FullName, user.Role.ToString()));
    }
}