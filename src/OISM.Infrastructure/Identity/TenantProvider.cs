using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using OISM.Application.Common.Interfaces;

namespace OISM.Infrastructure.Identity;

public sealed class TenantProvider : ITenantProvider
{
    public const string TenantIdClaim = "TenantId";
    public const string UserIdClaim = "UserId";
    public const string RoleClaim = "Role";
    public const string BranchIdsClaim = "BranchIds";

    private static readonly char[] BranchSeparators = { ',', ';', '[', ']', '"', ' ' };

    private readonly IHttpContextAccessor _httpContextAccessor;

    private Guid? _tenantId;
    private Guid? _userId;
    private string? _role;
    private List<Guid> _branchIds = new();

    public TenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId => _tenantId ?? TryReadGuidClaim(TenantIdClaim);

    public bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;

    public Guid? UserId =>
        _userId
        ?? TryReadGuidClaim(UserIdClaim)
        ?? TryReadGuidClaim(ClaimTypes.NameIdentifier)
        ?? TryReadGuidClaim("sub");

    public string? Role =>
        _role
        ?? FindClaimValue(RoleClaim)
        ?? FindClaimValue(ClaimTypes.Role);

    public IReadOnlyCollection<Guid> BranchIds =>
        _branchIds.Count > 0 ? _branchIds : ReadBranchIdsFromClaims();

    public void SetContext(
        Guid tenantId,
        Guid? userId = null,
        string? role = null,
        IEnumerable<Guid>? branchIds = null)
    {
        _tenantId = tenantId == Guid.Empty ? null : tenantId;
        _userId = userId == Guid.Empty ? null : userId;
        _role = string.IsNullOrWhiteSpace(role) ? null : role.Trim();
        _branchIds = branchIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList() ?? new List<Guid>();
    }

    public IDisposable BeginScope(Guid tenantId)
    {
        var previousTenantId = _tenantId;
        _tenantId = tenantId == Guid.Empty ? null : tenantId;
        return new ScopeHandle(() => _tenantId = previousTenantId);
    }

    public static IReadOnlyCollection<Guid> ParseBranchIds(ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return Array.Empty<Guid>();
        }

        var tokens = principal.FindAll(BranchIdsClaim)
            .SelectMany(c => c.Value.Split(BranchSeparators, StringSplitOptions.RemoveEmptyEntries));

        var result = new HashSet<Guid>();
        foreach (var token in tokens)
        {
            if (Guid.TryParse(token, out var parsed) && parsed != Guid.Empty)
            {
                result.Add(parsed);
            }
        }

        return result.ToList();
    }

    private Guid? TryReadGuidClaim(string claimType)
    {
        var raw = FindClaimValue(claimType);
        return Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty ? parsed : null;
    }

    private string? FindClaimValue(string claimType) =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(claimType)?.Value;

    private IReadOnlyCollection<Guid> ReadBranchIdsFromClaims() =>
        ParseBranchIds(_httpContextAccessor.HttpContext?.User);

    private sealed class ScopeHandle : IDisposable
    {
        private readonly Action _onDispose;
        private bool _disposed;

        public ScopeHandle(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _onDispose();
        }
    }
}
