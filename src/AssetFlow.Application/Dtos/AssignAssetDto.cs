namespace AssetFlow.Application.Dtos;

/// <summary>
/// Request DTO for assigning an asset to an employee.
/// </summary>
public record AssignAssetDto(
    Guid AssetId,
    Guid EmployeeId,
    string AssignedByUserId);