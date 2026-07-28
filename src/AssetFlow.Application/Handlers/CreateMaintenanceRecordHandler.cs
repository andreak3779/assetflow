using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new <see cref="MaintenanceRecord"/> and transitions the
/// referenced asset into <c>UnderMaintenance</c> so it cannot be
/// assigned to anyone while service is in progress.
/// </summary>
public class CreateMaintenanceRecordHandler : IRequestHandler<CreateMaintenanceRecordCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public CreateMaintenanceRecordHandler(IUnitOfWork uow, IDateTimeProvider clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<Guid> Handle(CreateMaintenanceRecordCommand request, CancellationToken cancellationToken)
    {
        var asset = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        // Domain transition — throws AssetNotAvailableException if already
        // UnderMaintenance, InvalidStatusTransitionException for terminal
        // states (Retired/Disposed).
        asset.SendToMaintenance(asset.Id);

        var record = MaintenanceRecord.Create(
            asset.Id,
            request.Description,
            request.PerformedBy,
            _clock);

        await _uow.MaintenanceRecords.AddAsync(record, cancellationToken);
        _uow.Assets.Update(asset);
        await _uow.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}