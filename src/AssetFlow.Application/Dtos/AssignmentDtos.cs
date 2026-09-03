using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Dtos;

public record AssetAssignmentDto(
    Guid Id,
    Guid AssetId,
    Guid EmployeeId,
    string AssignedByUserId,
    DateTimeOffset AssignedAt,
    DateTimeOffset? ReturnedAt,
    string? ReturnedByUserId,
    string? Notes,
    bool IsActive);

public record MaintenanceRecordDto(
    Guid Id,
    Guid AssetId,
    string Title,
    string Description,
    MaintenanceType Type,
    string LoggedByUserId,
    Guid? VendorId,
    decimal? Cost,
    DateOnly ScheduledDate,
    DateOnly? CompletedDate,
    string Status,
    string? Notes,
    string? ResolutionNotes,
    string? CancellationReason);

public record AssetIssueDto(
    Guid Id,
    Guid AssetId,
    Guid ReportedByEmployeeId,
    string Title,
    string Description,
    IssuePriority Priority,
    string Status,
    string? ResolvedByUserId,
    DateTimeOffset ReportedAt,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt,
    string? ResolutionNotes);