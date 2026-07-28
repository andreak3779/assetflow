using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to schedule a maintenance record against an asset and
/// flip that asset into <c>UnderMaintenance</c>.
/// </summary>
public record CreateMaintenanceRecordCommand(
    Guid AssetId,
    string Description,
    string PerformedBy,
    Guid? VendorId) : IRequest<Guid>;