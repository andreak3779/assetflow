using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Completes a scheduled or in-progress <see cref="MaintenanceRecord"/>
/// (P2.4 / Audit #4: <c>Complete</c> now accepts the
/// <c>InProgress</c> state too) and flips the associated asset back to
/// <c>Available</c> so it can be assigned again.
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

        // Domain transition — throws InvalidStatusTransitionException
        // unless the record is currently Scheduled or InProgress.
        // P2.4: optional CompletedDate and Cost pass through here. The
        // entity's Complete() defaults CompletedDate to today via
        // _clock when null.
        record.Complete(_clock, request.ResolutionNotes, request.CompletedDate, request.Cost);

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