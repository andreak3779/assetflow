using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to schedule a maintenance record against an asset and
/// flip that asset into <c>UnderMaintenance</c>. P2.4: the
/// <c>PerformedBy : string</c> shape is gone — the operator identity
/// is resolved from <c>IUserContext</c> in the handler and stamped on
/// the record as <c>LoggedByUserId</c>. <c>VendorId</c> is now
/// optional. <c>ScheduledDate : DateOnly</c> is required (was the
/// implicit "now" semantics).
/// </summary>
public record CreateMaintenanceRecordCommand(
    Guid AssetId,
    string Title,
    string Description,
    MaintenanceType Type,
    DateOnly ScheduledDate,
    decimal? Cost,
    Guid? VendorId,
    string? Notes) : IRequest<Guid>;