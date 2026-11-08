namespace AssetFlow.Application.Dtos;

using AssetFlow.Domain.Enums;

public record ReturnAssetDto(
    Guid AssetId,
    string ReturnedByUserId);

public record CreateMaintenanceRecordDto(
    Guid AssetId,
    string Title,
    string Description,
    MaintenanceType Type,
    DateOnly ScheduledDate,
    decimal? Cost,
    Guid? VendorId,
    string? Notes);

/// <summary>
/// P2 close-out: body for <c>PUT /api/maintenance/{id}</c>. Mirrors
/// <see cref="CreateMaintenanceRecordDto"/> but addresses an existing
/// record. <c>id</c> lives in the URL; the body reuses the route id
/// so the route handler can detect mismatches (consistent with
/// <c>PUT /api/assets/{id}</c> / <c>PUT /api/vendors/{id}</c>).
/// </summary>
public record UpdateMaintenanceDto(
    Guid MaintenanceRecordId,
    string Title,
    string Description,
    MaintenanceType Type,
    DateOnly ScheduledDate,
    decimal? Cost,
    Guid? VendorId,
    string? Notes);

public record CompleteMaintenanceDto(
    Guid MaintenanceRecordId,
    string ResolutionNotes,
    DateOnly? CompletedDate,
    decimal? Cost);

/// <summary>
/// Request body for <c>POST /api/issues</c>.
///
/// P1.5: the reporter is derived server-side from the authenticated
/// caller's linked <c>Employee</c> row. The body never carries a
/// reporter id — accepting one let any authenticated user file an
/// issue impersonating another employee.
/// </summary>
public record CreateAssetIssueDto(
    Guid AssetId,
    string Title,
    string Description,
    IssuePriority Priority);

public record UpdateIssueStatusDto(
    Guid IssueId,
    string NewStatus,
    string? ResolutionNotes);

public record CreateVendorDto(
    string Name,
    string ContactEmail,
    string Phone);

/// <summary>
/// P2 close-out: body for <c>PUT /api/vendors/{id}</c>. Carries the
/// full vendor shape so the route can be idempotent (same body twice
/// = same result). <c>id</c> lives in the URL, not the body — keeps
/// the contract consistent with <c>PUT /api/assets/{id}</c>.
/// </summary>
public record UpdateVendorDto(
    Guid VendorId,
    string Name,
    string ContactEmail,
    string Phone);

/// <summary>
/// P2 close-out: body for <c>POST /api/employees</c>. Mirrors the needs of
/// <c>CreateEmployeeCommand</c> — <see cref="EmployeeNumber"/> is the
/// employee identifier (format <c>EMP-NNNNN</c>, enforced by the validator
/// and the <c>EmployeeNumber</c> value object), while
/// <see cref="DepartmentId"/> and <see cref="ManagerId"/> are optional
/// org-structure links that may be null for a newly onboarded employee.
/// </summary>
public record CreateEmployeeDto(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    Guid? DepartmentId = null,
    Guid? ManagerId = null);