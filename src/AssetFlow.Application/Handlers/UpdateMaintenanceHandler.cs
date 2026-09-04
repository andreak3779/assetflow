using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Updates the freely-editable scheduling fields of a maintenance
/// record. Only valid while the record is still in
/// <see cref="AssetFlow.Domain.Enums.MaintenanceStatus.Scheduled"/>;
/// the entity's <c>UpdateDetails</c> method enforces this and throws
/// <c>InvalidStatusTransitionException</c> for terminal or in-flight
/// records. The exception middleware maps that to 409.
/// </summary>
public class UpdateMaintenanceHandler : IRequestHandler<UpdateMaintenanceCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public UpdateMaintenanceHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(
        UpdateMaintenanceCommand request, CancellationToken cancellationToken)
    {
        var record = await _uow.MaintenanceRecords.GetByIdAsync(
            request.MaintenanceRecordId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Maintenance record {request.MaintenanceRecordId} was not found.");

        record.UpdateDetails(
            title: request.Title,
            description: request.Description,
            type: request.Type,
            vendorId: request.VendorId,
            cost: request.Cost,
            scheduledDate: request.ScheduledDate,
            notes: request.Notes);

        _uow.MaintenanceRecords.Update(record);
        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }
}
