using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to mark a scheduled <c>MaintenanceRecord</c> as completed.
/// The associated asset is returned to <c>Available</c>. P2.4:
/// <c>CompletedDate</c> and <c>Cost</c> are optional — when
/// <c>CompletedDate</c> is null, the record's <c>CompletedDate</c>
/// is set to "today" via the injected clock.
/// </summary>
public record CompleteMaintenanceCommand(
    Guid MaintenanceRecordId,
    string ResolutionNotes,
    DateOnly? CompletedDate = null,
    decimal? Cost = null) : IRequest<Guid>;