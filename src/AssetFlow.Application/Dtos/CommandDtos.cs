namespace AssetFlow.Application.Dtos;

public record ReturnAssetDto(
    Guid AssetId,
    string ReturnedByUserId);

public record CreateMaintenanceRecordDto(
    Guid AssetId,
    string Description,
    string PerformedBy,
    Guid? VendorId);

public record CompleteMaintenanceDto(
    Guid MaintenanceRecordId,
    string ResolutionNotes);

public record CreateAssetIssueDto(
    Guid AssetId,
    string ReportedBy,
    string Description);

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