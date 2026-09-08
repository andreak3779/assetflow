using AssetFlow.Domain.Enums;

namespace AssetFlow.Domain.Entities;

/// <summary>
/// Append-only audit row. One per entity change captured by the
/// <c>AssetFlowDbContext.SaveChangesAsync</c> override (P3 close-out).
///
/// Schema:
///   - <see cref="EntityName"/> + <see cref="EntityId"/> identify the
///     affected row (e.g. <c>("Asset", "9d0f...-...-...")</c>).
///   - <see cref="Action"/> distinguishes Added / Modified / Removed.
///   - <see cref="UserId"/> is the operator from <c>IUserContext</c>;
///     null when the change ran outside an authenticated request
///     (background seeds, system jobs).
///   - <see cref="Timestamp"/> is UTC and stamped by the change-tracker
///     override (never trusted from the caller).
///   - <see cref="Changes"/> (Modified only) holds a JSON object of
///     <c>{ propertyName: { from, to } }</c> for the changed properties.
///   - <see cref="Snapshot"/> (Added / Removed only) holds the full
///     serialised entity at the time of the change.
///
/// Cosmos partition key: <see cref="EntityName"/>. The dashboard query
/// is "audit for asset X" — that's a single-partition lookup on a
/// composite index (<c>EntityName</c> + <c>EntityId</c>). Cosmos can
/// only ORDER BY across partitions inside a single <c>EntityName</c>;
/// cross-type reads are out of scope for this milestone.
/// </summary>
public class AuditLog
{
    public Guid Id { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public AuditAction Action { get; private set; }
    public string? UserId { get; private set; }
    public DateTimeOffset Timestamp { get; private set; }
    public string? Changes { get; private set; }
    public string? Snapshot { get; private set; }

    // EF Core materialisation.
    private AuditLog() { }

    /// <summary>
    /// Build an audit row for an Added or Removed change. The
    /// <paramref name="snapshot"/> is the serialised entity at the
    /// time of the change; for Added it's the new values, for Removed
    /// it's the original values.
    /// </summary>
    public static AuditLog ForAddedOrRemoved(
        string entityName, string entityId, AuditAction action, string? userId, string snapshot)
    {
        if (action is not (AuditAction.Added or AuditAction.Removed))
            throw new ArgumentException(
                "Use ForModified for Modified entries; this factory is for Added/Removed only.",
                nameof(action));

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            UserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            Snapshot = snapshot,
        };
    }

    /// <summary>
    /// Build an audit row for a Modified change. The
    /// <paramref name="changes"/> argument is a pre-serialised JSON
    /// diff (<c>{ propertyName: { from, to } }</c>) for the properties
    /// that actually changed; unchanged properties are excluded to
    /// keep the row small.
    /// </summary>
    public static AuditLog ForModified(
        string entityName, string entityId, string? userId, string changes)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = entityName,
            EntityId = entityId,
            Action = AuditAction.Modified,
            UserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            Changes = changes,
        };
    }
}
