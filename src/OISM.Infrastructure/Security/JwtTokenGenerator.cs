using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OISM.Application.Common.Constants;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;

namespace OISM.Infrastructure.Security;

public class JwtTokenGenerator(IOptions<JwtSettings> options) : IJwtTokenGenerator
{
    private readonly JwtSettings _settings = options.Value;

    public (string AccessToken, int ExpiresInSeconds) GenerateAccessToken(
        User user,
        IReadOnlyCollection<Guid> branchIds)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(nowUnix).UtcDateTime;
        var expiresAt = issuedAt.AddMinutes(_settings.AccessTokenMinutes);

        var branchIdsJson = JsonSerializer.Serialize(branchIds.Distinct().ToArray());

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(OismClaimTypes.UserId, user.Id.ToString()),
            new(OismClaimTypes.TenantId, user.TenantId.ToString()),
            new(OismClaimTypes.Role, user.Role.ToString()),
            new(OismClaimTypes.BranchIds, branchIdsJson, JsonClaimValueTypes.JsonArray),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Iat, nowUnix.ToString(), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: credentials);

        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return (encoded, _settings.AccessTokenMinutes * 60);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return "rt_" + Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public string HashRefreshToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public DateTimeOffset GetRefreshTokenExpiryUtc() =>
        DateTimeOffset.UtcNow.AddDays(_settings.RefreshTokenDays);
}