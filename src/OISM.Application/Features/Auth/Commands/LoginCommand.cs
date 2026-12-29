using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;

namespace OISM.Application.Features.Auth.Commands;

public record LoginCommand(string TenantCode, string Identifier, string Password) : IRequest<AuthTokenResponse>;

public record AuthTokenResponse(
    string AccessToken,
    int ExpiresInSeconds,
    string RefreshToken,
    UserSummaryDto User);

public record UserSummaryDto(
    Guid UserId,
    Guid TenantId,
    string FullName,
    string Role,
    IReadOnlyList<Guid> BranchIds);

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.TenantCode)
            .NotEmpty().WithMessage("Mã cửa hàng (tenantCode) là bắt buộc.")
            .MaximumLength(50);

        RuleFor(x => x.Identifier)
            .NotEmpty().WithMessage("Email hoặc số điện thoại là bắt buộc.")
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu là bắt buộc.");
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
        var normalizedTenantCode = req.TenantCode.Trim().ToUpperInvariant();
        var rawId = req.Identifier.Trim();
        var lowerId = rawId.ToLowerInvariant();
        var utcNow = DateTimeOffset.UtcNow;

        // 1. Resolve Tenant đang IsActive trước khi tìm User
        var tenant = await db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == normalizedTenantCode && t.IsActive, ct);

        if (tenant is null)
            throw new UnauthorizedAccessException("AUTH_INVALID_CREDENTIALS");

        // Gán TenantId để Global Query Filter & TenantSaveChangesInterceptor hoạt động đúng ngữ cảnh
        tenantProvider.SetTenant(tenant.Id);

        // 2. Chỉ tìm User thuộc đúng TenantId vừa resolve
        var user = await db.Users
            .FirstOrDefaultAsync(
                u => u.TenantId == tenant.Id
                     && (u.Email == lowerId || (u.Phone != null && u.Phone == rawId)),
                ct);

        if (user is null || !user.IsActive)
            throw new UnauthorizedAccessException("AUTH_INVALID_CREDENTIALS");

        // 3. Kiểm tra khóa tạm thời (15 phút sau 5 lần sai liên tiếp - OISM-17)
        if (user.IsLockedOut(utcNow))
        {
            var remainingMinutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEnd!.Value - utcNow).TotalMinutes));
            throw new UnauthorizedAccessException(
                $"AUTH_ACCOUNT_LOCKED: Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau {remainingMinutes} phút.");
        }

        // 4. Xác thực mật khẩu BCrypt
        if (!passwordHasher.Verify(req.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(utcNow);
            await db.SaveChangesAsync(ct);

            if (user.IsLockedOut(utcNow))
            {
                throw new UnauthorizedAccessException(
                    "AUTH_ACCOUNT_LOCKED: Tài khoản đã bị khóa 15 phút do đăng nhập sai 5 lần liên tiếp.");
            }

            throw new UnauthorizedAccessException("AUTH_INVALID_CREDENTIALS");
        }

        // 5. Đăng nhập thành công -> reset bộ đếm sai mật khẩu
        if (user.FailedLoginCount > 0 || user.LockoutEnd.HasValue)
        {
            user.ResetFailedLogin();
        }

        // 6. Nạp BranchIds từ UserBranches của user
        var branchIds = await db.UserBranches
            .AsNoTracking()
            .Where(ub => ub.TenantId == tenant.Id && ub.UserId == user.Id)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync(ct);

        var (accessToken, expiresInSeconds) = jwtGenerator.GenerateAccessToken(user, branchIds);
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
            new UserSummaryDto(user.Id, user.TenantId, user.FullName, user.Role.ToString(), branchIds));
    }
}