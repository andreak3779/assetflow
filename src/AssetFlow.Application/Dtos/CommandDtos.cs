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

public record CreateEmployeeDto(
    string FirstName,
    string LastName,
    string Email);