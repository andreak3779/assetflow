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

public record CreateAssetIssueDto(
    Guid AssetId,
    Guid ReportedByEmployeeId,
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

public record CreateEmployeeDto(
    string FirstName,
    string LastName,
    string Email);