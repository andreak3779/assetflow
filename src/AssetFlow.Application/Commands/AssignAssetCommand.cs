using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to assign an available asset to an employee.
/// </summary>
/// <param name="AssetId">The asset to assign.</param>
/// <param name="EmployeeId">The employee receiving the asset.</param>
/// <param name="AssignedByUserId">Identity user id of the operator performing the assignment.</param>
public record AssignAssetCommand(
    Guid AssetId,
    Guid EmployeeId,
    string AssignedByUserId) : MediatR.IRequest<Guid>;