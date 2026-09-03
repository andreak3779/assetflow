namespace AssetFlow.Domain.Enums;

/// <summary>
/// Lifecycle of a <c>MaintenanceRecord</c>. The lifecycle is:
/// <c>Scheduled</c> -> <c>InProgress</c> -> <c>Completed</c>, with
/// <c>Cancelled</c> reachable only from <c>Scheduled</c> (a record that
/// is already in progress can no longer be cancelled — the work has
/// begun, so the only valid forward transitions are to
/// <c>Completed</c> or to an <c>InProgress</c> record that completes
/// or remains open).
/// </summary>
public enum MaintenanceStatus
{
    /// <summary>The work is scheduled for a future <c>ScheduledDate</c> but has not started.</summary>
    Scheduled = 0,

    /// <summary>P2.4 / Audit #4: work has begun. A record can sit in this state during long-running repairs.</summary>
    InProgress = 1,

    /// <summary>Work finished successfully; resolution notes recorded.</summary>
    Completed = 2,

    /// <summary>Record was cancelled before work began. Cannot be reached from <c>InProgress</c>.</summary>
    Cancelled = 3,
}
