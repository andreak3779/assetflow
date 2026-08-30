namespace AssetFlow.Domain.Enums;

/// <summary>
/// Role of an <c>ApplicationUser</c>. Lives in the Domain layer because
/// authorization policy names derive from these values; the actual JWT
/// claim mapping is wired in <c>AssetFlow.Infrastructure.Identity</c>.
/// </summary>
public enum UserRole
{
    /// <summary>Full administrative access. Can create/update/deactivate any entity.</summary>
    Admin = 0,

    /// <summary>Department-scoped write access. Can assign/return assets, schedule maintenance.</summary>
    Manager = 1,

    /// <summary>Read-only access to their own assignments plus the public lookup data.</summary>
    Employee = 2,

    /// <summary>Read-only across all entities. Reports, dashboards, exports.</summary>
    Auditor = 3,
}