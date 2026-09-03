using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new <see cref="MaintenanceRecord"/> and transitions the
/// referenced asset into <c>UnderMaintenance</c> so it cannot be
/// assigned to anyone while service is in progress. P2.4: the
/// <c>LoggedByUserId</c> is resolved from <see cref="IUserContext"/>
/// via the P1.5 hard requirement (throws
/// <see cref="UnauthorizedAccessException"/> for anonymous
/// callers — the controller's <c>[Authorize]</c> attribute is the
/// primary guard; this re-check is defence in depth).
/// </summary>
public class CreateMaintenanceRecordHandler : IRequestHandler<CreateMaintenanceRecordCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;
    private readonly IUserContext _userContext;

    public CreateMaintenanceRecordHandler(
        IUnitOfWork uow,
        IDateTimeProvider clock,
        IUserContext userContext)
    {
        _uow = uow;
        _clock = clock;
        _userContext = userContext;
    }

    public async Task<Guid> Handle(CreateMaintenanceRecordCommand request, CancellationToken cancellationToken)
    {
        // P1.5 hard requirement: no anonymous maintenance creation.
        // The controller's [Authorize] normally enforces this, but the
        // handler re-checks defensively in case the attribute is ever
        // forgotten. RequireUserId() throws UnauthorizedAccessException
        // for anonymous callers — the ExceptionMiddleware maps that to
        // 403.
        var loggedByUserId = _userContext.RequireUserId();

        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        // Domain transition — throws AssetNotAvailableException if already
        // UnderMaintenance, InvalidStatusTransitionException for terminal
        // states (Retired/Disposed).
        asset.SendToMaintenance();

        var record = MaintenanceRecord.Create(
            asset.Id,
            request.Title,
            request.Description,
            request.Type,
            loggedByUserId,
            request.VendorId,
            request.Cost,
            request.ScheduledDate,
            request.Notes);

        await _uow.MaintenanceRecords.AddAsync(record, cancellationToken);
        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}