using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Domain.Entities;

public class AssetIssue
{
    public Guid Id { get; private set; }
    public Guid AssetId { get; private set; }
    /// <summary>
    /// FK to the <see cref="Employee"/> who filed the issue. Replaces
    /// the old <c>ReportedBy : string</c> (P2.3) — a string was
    /// ambiguous (user id? display name? both?) and couldn't be joined
    /// back to an employee row. Required: every issue must be filed
    /// by a known employee.
    /// </summary>
    public Guid ReportedByEmployeeId { get; private set; }
    /// <summary>
    /// Short summary of the issue, distinct from the longer
    /// <see cref="Description"/>. Required and bounded to 200 chars
    /// at the validator level (P2.3 / plan's "Domain Model" table).
    /// </summary>
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    /// <summary>
    /// Severity at the time of filing. Independent of
    /// <see cref="Status"/>: a <c>Critical</c> issue can still be
    /// <c>Closed</c>, and a <c>Low</c> issue can be <c>InProgress</c>.
    /// Drives queue ordering and SLA reporting.
    /// </summary>
    public IssuePriority Priority { get; private set; }
    public AssetIssueStatus Status { get; private set; }
    public DateTimeOffset ReportedAt { get; private set; }
    /// <summary>
    /// Identity id of the <see cref="ApplicationUser"/> who resolved
    /// the issue (P2.3 / audit trail). Set on <see cref="Resolve"/>;
    /// null until then. Identity id rather than FK because Identity
    /// rows live on the SQLite context (P1.1 split) and we don't want
    /// a cross-context FK.
    /// </summary>
    public string? ResolvedByUserId { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public string? ResolutionNotes { get; private set; }

    private AssetIssue() { }

    private AssetIssue(
        Guid assetId,
        Guid reportedByEmployeeId,
        string title,
        string description,
        IssuePriority priority,
        IDateTimeProvider dateTimeProvider)
    {
        Id = Guid.NewGuid();
        AssetId = assetId;
        ReportedByEmployeeId = reportedByEmployeeId;
        Title = title;
        Description = description;
        Priority = priority;
        Status = AssetIssueStatus.Open;
        ReportedAt = dateTimeProvider.UtcNow;
    }

    /// <summary>
    /// Files a new issue. Validates that <paramref name="title"/> is
    /// non-empty and <paramref name="reportedByEmployeeId"/> is a real
    /// Guid (not <see cref="Guid.Empty"/>) — both are also enforced at
    /// the validator layer so the boundary surfaces a 400 before this
    /// is reached, but the entity defends itself for direct callers
    /// (tests, future internal callers).
    /// </summary>
    public static AssetIssue Create(
        Guid assetId,
        Guid reportedByEmployeeId,
        string title,
        string description,
        IssuePriority priority,
        IDateTimeProvider dateTimeProvider)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        if (reportedByEmployeeId == Guid.Empty)
            throw new ArgumentException(
                "ReportedByEmployeeId must be a non-empty Guid.",
                nameof(reportedByEmployeeId));

        return new AssetIssue(
            assetId, reportedByEmployeeId, title, description, priority, dateTimeProvider);
    }

    public void StartProgress()
    {
        if (Status != AssetIssueStatus.Open)
            throw new InvalidStatusTransitionException(
                $"Cannot start progress on an issue in status '{Status}'.");

        Status = AssetIssueStatus.InProgress;
    }

    /// <summary>
    /// Transitions the issue to <c>Resolved</c>. Records
    /// <paramref name="resolvedByUserId"/> for the audit trail
    /// (P2.3). The handler resolves the id from
    /// <c>IUserContext.RequireUserId()</c> so the entity never has to
    /// know about HTTP.
    /// </summary>
    public void Resolve(IDateTimeProvider dateTimeProvider, string resolutionNotes, string resolvedByUserId)
    {
        if (Status != AssetIssueStatus.InProgress)
            throw new InvalidStatusTransitionException(
                $"Cannot resolve an issue in status '{Status}'.");

        Status = AssetIssueStatus.Resolved;
        ResolvedAt = dateTimeProvider.UtcNow;
        ResolvedByUserId = resolvedByUserId;
        ResolutionNotes = resolutionNotes;
    }

    public void Close(IDateTimeProvider dateTimeProvider)
    {
        if (Status != AssetIssueStatus.Resolved)
            throw new InvalidStatusTransitionException(
                $"Cannot close an issue in status '{Status}'.");

        Status = AssetIssueStatus.Closed;
        ClosedAt = dateTimeProvider.UtcNow;
    }
}
