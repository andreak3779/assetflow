using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to return a previously-assigned asset back to inventory.
/// Looks up the active assignment for the asset, closes it, and flips
/// the asset status back to <c>Available</c>.
/// </summary>
/// <param name="AssetId">The asset being returned.</param>
/// <param name="ReturnedByUserId">Identity user id of the operator performing the return.</param>
public record ReturnAssetCommand(
    Guid AssetId,
    string ReturnedByUserId) : IRequest<Guid>;