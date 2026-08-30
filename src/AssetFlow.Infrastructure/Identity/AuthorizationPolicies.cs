namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Authorization policy names + role-name constants. Centralised so the
/// policy strings used in <c>[Authorize(Policy = ...)]</c> attributes
/// don't drift from the names registered in the DI container.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Full administrative access. Single role: Admin.</summary>
    public const string AdminOnly = "AssetFlow.AdminOnly";

    /// <summary>Manager or above. Roles: Admin, Manager.</summary>
    public const string ManagerOrAbove = "AssetFlow.ManagerOrAbove";

    /// <summary>Any authenticated user. Roles: Admin, Manager, Employee, Auditor.</summary>
    public const string Authenticated = "AssetFlow.Authenticated";

    /// <summary>Read-only across all entities. Roles: Admin, Auditor.</summary>
    public const string AdminOrAuditor = "AssetFlow.AdminOrAuditor";
}

/// <summary>
/// String constants for the <see cref="AssetFlow.Domain.Enums.UserRole"/>
/// values, used by ASP.NET Core Identity as role names on
/// <c>IdentityRole</c> rows. The values match <c>UserRole.ToString()</c>
/// exactly (default enum string conversion).
/// </summary>
public static class UserRoleNames
{
    public const string Admin = nameof(AssetFlow.Domain.Enums.UserRole.Admin);     // "Admin"
    public const string Manager = nameof(AssetFlow.Domain.Enums.UserRole.Manager); // "Manager"
    public const string Employee = nameof(AssetFlow.Domain.Enums.UserRole.Employee);// "Employee"
    public const string Auditor = nameof(AssetFlow.Domain.Enums.UserRole.Auditor); // "Auditor"
}