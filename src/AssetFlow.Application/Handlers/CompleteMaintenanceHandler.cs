using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Completes a scheduled <see cref="MaintenanceRecord"/> and flips the
/// associated asset back to <c>Available</c> so it can be assigned again.
/// </summary>
public class CompleteMaintenanceHandler : IRequestHandler<CompleteMaintenanceCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public CompleteMaintenanceHandler(IUnitOfWork uow, IDateTimeProvider clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<Guid> Handle(CompleteMaintenanceCommand request, CancellationToken cancellationToken)
    {
        var record = await _uow.MaintenanceRecords
            .GetByIdAsync(request.MaintenanceRecordId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Maintenance record {request.MaintenanceRecordId} not found.");

        // Domain transition — throws InvalidStatusTransitionException if
        // not currently Scheduled.
        record.Complete(_clock, request.ResolutionNotes);

        // Look up the asset and return it to inventory.
        var asset = await _uow.Assets.GetByIdAsync(record.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Asset {record.AssetId} referenced by maintenance record not found.");

        asset.Return();

        _uow.MaintenanceRecords.Update(record);
        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}