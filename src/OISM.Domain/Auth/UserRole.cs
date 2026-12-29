namespace OISM.Domain.Auth;

/// <summary>
/// RBAC roles defined in FR-AUTH-03 and OISM-12.
/// Stored as varchar(20) with PostgreSQL CHECK constraint.
/// </summary>
public enum UserRole
{
    Owner,
    Staff,
    Cashier
}