using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to create a new asset. The handler validates the tag is unique,
/// constructs an <c>Asset</c> aggregate via its domain factory, and persists it.
///
/// P1.5: the operator's user id is no longer on the command — handlers
/// resolve it from <c>IUserContext</c>. The <c>[Authorize]</c> attribute
/// on the controller guarantees an authenticated principal.
/// </summary>
public record CreateAssetCommand(CreateAssetDto Dto) : IRequest<Guid>;