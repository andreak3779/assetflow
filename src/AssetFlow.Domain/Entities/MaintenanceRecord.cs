using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Domain.Entities;

/// <summary>
/// A scheduled or completed maintenance event on an <see cref="Asset"/>.
/// B3 (P2.4) extends the original shape with <c>Title</c>, <c>Type</c>,
/// <c>ScheduledDate</c> (DateOnly), <c>CompletedDate</c> (DateOnly),
/// <c>Cost</c>, <c>LoggedByUserId</c>, <c>VendorId</c>, <c>Notes</c>,
/// and an explicit <c>InProgress</c> lifecycle state. The state machine
/// enforces the valid transitions; the handler exposes them.
/// </summary>
public class MaintenanceRecord
{
    public Guid Id { get; private set; }
    public Guid AssetId { get; private set; }
    /// <summary>
    /// Short summary of the maintenance work, distinct from the longer
    /// <see cref="Description"/>. P2.4: required, ≤ 200 chars.
    /// </summary>
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    /// <summary>
    /// Category of work (Repair / Upgrade / Inspection / Replacement).
    /// Independent of <see cref="Status"/>: a <c>Repair</c> can be
    /// <c>Scheduled</c> or <c>Completed</c>. P2.4: required.
    /// </summary>
    public MaintenanceType Type { get; private set; }
    /// <summary>
    /// Identity id of the user who logged the record (P2.4 audit trail).
    /// Set by the create handler from <c>IUserContext.RequireUserId()</c>
    /// — never empty on disk.
    /// </summary>
    public string LoggedByUserId { get; private set; } = string.Empty;
    /// <summary>
    /// Optional vendor performing the work (P2.4). <c>null</c> when the
    /// work is performed in-house.
    /// </summary>
    public Guid? VendorId { get; private set; }
    /// <summary>
    /// Total cost of the maintenance, if known. P2.4. Captured at
    /// <see cref="Complete"/> time if not supplied at creation.
    /// </summary>
    public decimal? Cost { get; private set; }
    /// <summary>
    /// Calendar date on which the work is scheduled to begin. P2.4:
    /// required (was <c>ScheduledAt : DateTimeOffset</c>).
    /// <see cref="DateOnly"/> matches the plan's "Domain Model" table
    /// and the B1 <c>Asset.WarrantyExpiry</c> precedent.
    /// </summary>
    public DateOnly ScheduledDate { get; private set; }
    /// <summary>
    /// Calendar date on which the work was completed. <c>null</c> until
    /// the record transitions to <see cref="MaintenanceStatus.Completed"/>.
    /// Set by <see cref="Complete"/>; defaults to today if no explicit
    /// value is supplied.
    /// </summary>
    public DateOnly? CompletedDate { get; private set; }
    public MaintenanceStatus Status { get; private set; }
    /// <summary>
    /// Free-form notes captured at any point in the lifecycle. P2.4
    /// (Audit #8). Distinct from <see cref="ResolutionNotes"/> — these
    /// are general-purpose; <c>ResolutionNotes</c> record what was
    /// actually done to resolve the problem.
    /// </summary>
    public string? Notes { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public string? CancellationReason { get; private set; }

    private MaintenanceRecord() { }

    /// <summary>
    /// Schedules a new maintenance record. Validates that
    /// <paramref name="title"/> is non-empty and
    /// <paramref name="loggedByUserId"/> is a real identity id. The
    /// "scheduled date not in past" rule is enforced at the validator
    /// layer (so the wire boundary surfaces a 400). The entity defends
    /// itself for direct callers (tests, future internal callers).
    /// <paramref name="notes"/> is optional free-form context captured at
    /// schedule time and is mutable throughout the record's lifetime via
    /// <see cref="UpdateNotes"/>.
    /// </summary>
    public static MaintenanceRecord Create(
        Guid assetId,
        string title,
        string description,
        MaintenanceType type,
        string loggedByUserId,
        Guid? vendorId,
        decimal? cost,
        DateOnly scheduledDate,
        string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        if (string.IsNullOrWhiteSpace(loggedByUserId))
            throw new ArgumentException("LoggedByUserId is required.", nameof(loggedByUserId));

        return new MaintenanceRecord
        {
            Id = Guid.NewGuid(),
            AssetId = assetId,
            Title = title,
            Description = description,
            Type = type,
            LoggedByUserId = loggedByUserId,
            VendorId = vendorId,
            Cost = cost,
            ScheduledDate = scheduledDate,
            Notes = notes,
            Status = MaintenanceStatus.Scheduled,
        };
    }

    /// <summary>
    /// Transitions the record from <c>Scheduled</c> to <c>InProgress</c>
    /// (P2.4 / Audit #4). Useful when a technician starts work before the
    /// calendar date — the lifecycle now supports the "started but not
    /// yet finished" case.
    /// </summary>
    public void StartProgress()
    {
        if (Status != MaintenanceStatus.Scheduled)
            throw new InvalidStatusTransitionException(
                $"Cannot start progress on a maintenance record in status '{Status}'.");

        Status = MaintenanceStatus.InProgress;
    }

    public void Complete(IDateTimeProvider dateTimeProvider, string resolutionNotes, DateOnly? completedDate = null, decimal? cost = null)
    {
        if (Status != MaintenanceStatus.Scheduled && Status != MaintenanceStatus.InProgress)
            throw new InvalidStatusTransitionException(
                $"Cannot complete a maintenance record in status '{Status}'.");

        Status = MaintenanceStatus.Completed;
        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        CompletedDate = completedDate ?? today;
        if (cost.HasValue) Cost = cost;
        ResolutionNotes = resolutionNotes;
    }

    public void Cancel(string reason)
    {
        // Audit #4: cancellation is only valid from Scheduled. Once work has
        // begun (InProgress) the record must be completed instead — we don't
        // allow "ghost cancellation" of in-flight work.
        if (Status != MaintenanceStatus.Scheduled)
            throw new InvalidStatusTransitionException(
                $"Cannot cancel a maintenance record in status '{Status}'. Only scheduled records can be cancelled.");

        Status = MaintenanceStatus.Cancelled;
        CancellationReason = reason;
    }

    /// <summary>
    /// Updates the free-form notes field. Permitted at any lifecycle
    /// stage — the notes are not part of the audit trail.
    /// </summary>
    public void UpdateNotes(string? notes)
    {
        Notes = notes;
    }

    /// <summary>
    /// P2 close-out: updates the freely-editable scheduling fields of a
    /// maintenance record. Only valid while the record is still
    /// <see cref="MaintenanceStatus.Scheduled"/> — once work has
    /// started, finished, or been cancelled the record is sealed for
    /// auditing purposes. Callers must transition to <c>InProgress</c> /
    /// <c>Completed</c> / <c>Cancelled</c> through the dedicated
    /// methods instead.
    /// </summary>
    public void UpdateDetails(
        string title,
        string description,
        MaintenanceType type,
        Guid? vendorId,
        decimal? cost,
        DateOnly scheduledDate,
        string? notes)
    {
        if (Status != MaintenanceStatus.Scheduled)
            throw new InvalidStatusTransitionException(
                $"Cannot edit a maintenance record in status '{Status}'. Only 'Scheduled' records can be updated.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));

        Title = title;
        Description = description;
        Type = type;
        VendorId = vendorId;
        Cost = cost;
        ScheduledDate = scheduledDate;
        Notes = notes;
    }
}
