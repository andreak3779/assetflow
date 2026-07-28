using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Domain.Entities;

public class MaintenanceRecord
{
    public Guid Id { get; private set; }
    public Guid AssetId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string PerformedBy { get; private set; } = string.Empty;
    public MaintenanceStatus Status { get; private set; }
    public DateTimeOffset ScheduledAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public string? CancellationReason { get; private set; }

    private MaintenanceRecord() { }

    private MaintenanceRecord(
        Guid assetId,
        string description,
        string performedBy,
        IDateTimeProvider dateTimeProvider)
    {
        Id = Guid.NewGuid();
        AssetId = assetId;
        Description = description;
        PerformedBy = performedBy;
        Status = MaintenanceStatus.Scheduled;
        ScheduledAt = dateTimeProvider.UtcNow;
    }

    public static MaintenanceRecord Create(
        Guid assetId,
        string description,
        string performedBy,
        IDateTimeProvider dateTimeProvider)
    {
        return new MaintenanceRecord(assetId, description, performedBy, dateTimeProvider);
    }

    public void Complete(IDateTimeProvider dateTimeProvider, string resolutionNotes)
    {
        if (Status != MaintenanceStatus.Scheduled)
            throw new InvalidStatusTransitionException(
                $"Cannot complete a maintenance record in status '{Status}'.");

        Status = MaintenanceStatus.Completed;
        CompletedAt = dateTimeProvider.UtcNow;
        ResolutionNotes = resolutionNotes;
    }

    public void Cancel(IDateTimeProvider dateTimeProvider, string reason)
    {
        if (Status != MaintenanceStatus.Scheduled)
            throw new InvalidStatusTransitionException(
                $"Cannot cancel a maintenance record in status '{Status}'.");

        Status = MaintenanceStatus.Cancelled;
        CancelledAt = dateTimeProvider.UtcNow;
        CancellationReason = reason;
    }
}
