namespace AssetFlow.Application.Dtos;

public record VendorDto(
    Guid Id,
    string Name,
    string ContactEmail,
    string Phone);

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    Guid? DepartmentId,
    Guid? ManagerId,
    bool IsActive);

public record CategoryDto(
    Guid Id,
    string Name,
    string Description,
    bool IsActive);

public record DepartmentDto(
    Guid Id,
    string Name,
    string Code,
    Guid? ManagerId,
    bool IsActive);

public record DashboardSummaryDto(
    int TotalAssets,
    int AvailableAssets,
    int AssignedAssets,
    int UnderMaintenanceAssets,
    /// <summary>
    /// Count of issues that are still being worked on: <c>Open</c> or
    /// <c>InProgress</c>. Resolved and closed issues are excluded. The
    /// "Active" name matches the lifecycle stage, not the <c>Open</c> enum
    /// value (bug #5: previously called <c>OpenIssues</c>, which was
    /// misleading because it counted InProgress too).
    /// </summary>
    int ActiveIssues,
    int ActiveAssignments,
    /// <summary>
    /// P3.2: which slice of the data the handler used. <c>"all"</c>
    /// for Admin/Auditor (no filter), <c>"team"</c> for Manager
    /// (filtered to direct reports + their assets/issues/assignments),
    /// <c>"self"</c> for Employee (own assignments and issues only),
    /// <c>"unknown"</c> when the caller couldn't be resolved to an
    /// Employee (no <c>ApplicationUser.EmployeeId</c> link). The UI
    /// renders the value as the page header subtitle.
    /// </summary>
    string Scope);