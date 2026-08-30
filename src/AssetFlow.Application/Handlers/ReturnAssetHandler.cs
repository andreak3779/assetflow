using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Returns a previously-assigned asset to inventory. Closes the active
/// assignment record and flips the asset status back to <c>Available</c>.
///
/// P1.5: the operator's user id is now resolved from <see cref="IUserContext"/>
/// rather than the command body. The controller's <c>[Authorize]</c>
/// attribute guarantees an authenticated principal before this runs.
/// </summary>
public class ReturnAssetHandler : IRequestHandler<ReturnAssetCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;
    private readonly IUserContext _userContext;

    public ReturnAssetHandler(IUnitOfWork uow, IDateTimeProvider clock, IUserContext userContext)
    {
        _uow = uow;
        _clock = clock;
        _userContext = userContext;
    }

    public async Task<Guid> Handle(ReturnAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        var activeAssignment = await _uow.AssetAssignments
            .GetActiveByAssetIdAsync(request.AssetId, cancellationToken)
            ?? throw new AssetNotAvailableException(
                $"No active assignment found for asset {request.AssetId}.");

        // Domain transitions — throws if invalid (e.g. asset not Assigned).
        activeAssignment.Return(_userContext.RequireUserId(), _clock);
        asset.Return();

        _uow.AssetAssignments.Update(activeAssignment);
        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return activeAssignment.Id;
    }
}