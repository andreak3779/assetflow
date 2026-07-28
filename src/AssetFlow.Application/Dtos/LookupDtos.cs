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
    bool IsActive);

public record DashboardSummaryDto(
    int TotalAssets,
    int AvailableAssets,
    int AssignedAssets,
    int UnderMaintenanceAssets,
    int OpenIssues,
    int ActiveAssignments);