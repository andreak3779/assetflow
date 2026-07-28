using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to mark a scheduled <c>MaintenanceRecord</c> as completed.
/// The associated asset is returned to <c>Available</c>.
/// </summary>
public record CompleteMaintenanceCommand(
    Guid MaintenanceRecordId,
    string ResolutionNotes) : IRequest<Guid>;