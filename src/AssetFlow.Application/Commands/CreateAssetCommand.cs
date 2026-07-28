using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to create a new asset. The handler validates the tag is unique,
/// constructs an <c>Asset</c> aggregate via its domain factory, and persists it.
/// </summary>
/// <param name="Dto">Payload describing the asset.</param>
/// <param name="CreatedByUserId">Identity user id of the operator creating the asset.</param>
public record CreateAssetCommand(
    CreateAssetDto Dto,
    string CreatedByUserId) : IRequest<Guid>;