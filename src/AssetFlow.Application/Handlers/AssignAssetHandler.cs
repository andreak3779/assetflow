using AssetFlow.Application.Commands;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Assigns an available asset to an employee. Creates an <see cref="AssetAssignment"/> record,
/// flips the asset status to <c>Assigned</c>, and persists all changes through the unit of work.
///
/// P1.5: the operator's user id is now resolved from <see cref="IUserContext"/>
/// rather than the command body. The controller's <c>[Authorize]</c>
/// attribute guarantees an authenticated principal before this runs.
/// </summary>
public class AssignAssetHandler : IRequestHandler<AssignAssetCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;
    private readonly IUserContext _userContext;

    public AssignAssetHandler(IUnitOfWork uow, IDateTimeProvider clock, IUserContext userContext)
    {
        _uow = uow;
        _clock = clock;
        _userContext = userContext;
    }

    public async Task<Guid> Handle(AssignAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        var existingAssignment = await _uow.AssetAssignments
            .GetActiveByAssetIdAsync(request.AssetId, cancellationToken);

        if (existingAssignment is not null)
            throw new AssetAlreadyAssignedException(asset.Id);

        // Domain transition — throws AssetNotAvailableException for non-Available states,
        // AssetAlreadyAssignedException for re-assignment without an intervening return.
        // AssignTo also records the EmployeeId on the asset (AssignedToEmployeeId),
        // so the state machine now has a real contract: this is the only place that
        // can move an asset from Available to Assigned.
        asset.AssignTo(request.EmployeeId);

        var assignment = AssetAssignment.Create(
            asset.Id,
            request.EmployeeId,
            _userContext.RequireUserId(),
            _clock,
            request.Notes);

        await _uow.AssetAssignments.AddAsync(assignment, cancellationToken);
        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return assignment.Id;
    }
}