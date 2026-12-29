using OISM.Domain.Common;
using OISM.Domain.Tenants;

namespace OISM.Domain.Auth;

public class User : BaseEntity, ITenantEntity
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public Guid TenantId { get; set; }
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }

    public Tenant Tenant { get; private set; } = null!;
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();
    public ICollection<UserBranch> UserBranches { get; private set; } = new List<UserBranch>();

    private User() { }

    public User(
        Guid tenantId,
        string email,
        string passwordHash,
        string fullName,
        UserRole role,
        string? phone = null,
        Guid? createdBy = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("PasswordHash is required.", nameof(passwordHash));

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("FullName is required.", nameof(fullName));

        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        PasswordHash = passwordHash;
        FullName = fullName.Trim();
        Role = role;
        IsActive = true;
        FailedLoginCount = 0;
        LockoutEnd = null;
        CreatedBy = createdBy;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public bool IsLockedOut(DateTimeOffset utcNow) =>
        LockoutEnd.HasValue && LockoutEnd.Value > utcNow;

    public void RecordFailedLogin(DateTimeOffset utcNow)
    {
        if (LockoutEnd.HasValue && LockoutEnd.Value <= utcNow)
        {
            FailedLoginCount = 0;
            LockoutEnd = null;
        }

        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLoginAttempts)
        {
            LockoutEnd = utcNow.Add(LockoutDuration);
        }
    }

    public void ResetFailedLogin()
    {
        FailedLoginCount = 0;
        LockoutEnd = null;
    }
}