namespace AssetFlow.Domain.Enums;

/// <summary>
/// What kind of change the audit row records. Mirrors EF Core's
/// <c>EntityState</c> taxonomy, narrowed to the three transitions the
/// change-tracker actually emits. P3 close-out: persisted as a string
/// column on the <c>AuditLog</c> document for forward-compatibility
/// (adding <c>SoftDeleted</c> later doesn't break readers).
/// </summary>
public enum AuditAction
{
    /// <summary>An entity was added to the change tracker and persisted.</summary>
    Added = 0,

    /// <summary>One or more properties on a tracked entity changed.</summary>
    Modified = 1,

    /// <summary>An entity was marked <c>Removed</c> and persisted.</summary>
    Removed = 2,
}
