using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;

namespace OISM.Application.Features.Auth.Commands;

public record LogoutCommand(string RefreshToken, Guid UserId) : IRequest;

public class LogoutCommandHandler(
    IApplicationDbContext db,
    IJwtTokenGenerator jwtGenerator) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand req, CancellationToken ct)
    {
        var hash = jwtGenerator.HashRefreshToken(req.RefreshToken);

        // Global Query Filter tự động cô lập theo TenantId từ JWT
        var token = await db.RefreshTokens
            .FirstOrDefaultAsync(x => x.TokenHash == hash && x.UserId == req.UserId, ct);

        if (token is not null && !token.IsRevoked)
        {
            token.Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
        }
    }
}