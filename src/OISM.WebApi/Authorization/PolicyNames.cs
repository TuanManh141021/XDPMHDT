namespace OISM.WebApi.Authorization;

public static class PolicyNames
{
    public const string OwnerOnly = "OwnerOnly";
    public const string OwnerOrStaff = "OwnerOrStaff";
    public const string OwnerOrCashier = "OwnerOrCashier";
    public const string AllAuthenticated = "AllAuthenticated";
}