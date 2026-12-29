using OISM.Domain.Auth;

namespace OISM.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    (string AccessToken, int ExpiresInSeconds) GenerateAccessToken(
        User user,
        IReadOnlyCollection<Guid> branchIds);
    string GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
    DateTimeOffset GetRefreshTokenExpiryUtc();
}