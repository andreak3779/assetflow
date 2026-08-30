namespace AssetFlow.Domain.Enums;

/// <summary>
/// Priority of an <c>AssetIssue</c>. Independent of <see cref="AssetIssueStatus"/>:
/// a <c>Low</c>-priority issue can still be <c>InProgress</c>, and a <c>Critical</c>
/// issue can be <c>Closed</c>. Drives queue ordering and SLA reporting.
/// </summary>
public enum IssuePriority
{
    /// <summary>No impact, can wait. Cosmetic or non-blocking.</summary>
    Low = 0,

    /// <summary>Some impact, but a workaround exists or the user is productive.</summary>
    Medium = 1,

    /// <summary>Significant impact, user is blocked or the asset is degraded.</summary>
    High = 2,

    /// <summary>Outage or imminent data loss. Same-day response required.</summary>
    Critical = 3,
}
