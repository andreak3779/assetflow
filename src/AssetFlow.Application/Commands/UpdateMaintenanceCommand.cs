using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to update an existing scheduled maintenance record. P2
/// close-out: only valid while the record is still in
/// <see cref="MaintenanceStatus.Scheduled"/>; the handler enforces
/// this so the wire boundary returns 409 (<c>InvalidStatusTransitionException</c>)
/// rather than silently overwriting a sealed record.
/// </summary>
public record UpdateMaintenanceCommand(
    Guid MaintenanceRecordId,
    string Title,
    string Description,
    MaintenanceType Type,
    DateOnly ScheduledDate,
    decimal? Cost,
    Guid? VendorId,
    string? Notes) : IRequest<bool>;
