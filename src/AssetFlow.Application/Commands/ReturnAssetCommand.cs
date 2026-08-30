using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to return a previously-assigned asset back to inventory.
///
/// P1.5: the operator's user id is no longer on the command — handlers
/// resolve it from <c>IUserContext</c>. The <c>[Authorize]</c> attribute
/// on the controller guarantees an authenticated principal.
/// </summary>
public record ReturnAssetCommand(Guid AssetId) : IRequest<Guid>;