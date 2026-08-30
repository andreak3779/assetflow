namespace AssetFlow.Domain.Enums;

/// <summary>
/// Type of a <c>MaintenanceRecord</c>. Used for reporting and filtering
/// (e.g. "warranty-expiring" report groups by <c>MaintenanceType.Repair</c>).
/// The actual lifecycle status is tracked separately by <see cref="MaintenanceStatus"/>.
/// </summary>
public enum MaintenanceType
{
    /// <summary>Corrective work to fix a fault or damage.</summary>
    Repair = 0,

    /// <summary>Hardware or software upgrade (e.g. RAM, SSD, OS image).</summary>
    Upgrade = 1,

    /// <summary>Routine inspection / health check with no corrective action.</summary>
    Inspection = 2,

    /// <summary>Full component replacement (e.g. battery, screen, motherboard).</summary>
    Replacement = 3,
}
