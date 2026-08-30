using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to assign an available asset to an employee.
///
/// P1.5: the operator's user id is no longer on the command — handlers
/// resolve it from <c>IUserContext</c>. The <c>[Authorize]</c> attribute
/// on the controller guarantees an authenticated principal.
/// </summary>
public record AssignAssetCommand(
    Guid AssetId,
    Guid EmployeeId,
    string? Notes = null) : MediatR.IRequest<Guid>;