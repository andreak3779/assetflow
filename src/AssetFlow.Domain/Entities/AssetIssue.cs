using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Domain.Entities;

public class AssetIssue
{
    public Guid Id { get; private set; }
    public Guid AssetId { get; private set; }
    public string ReportedBy { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public AssetIssueStatus Status { get; private set; }
    public DateTimeOffset ReportedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public string? ResolutionNotes { get; private set; }

    private AssetIssue() { }

    private AssetIssue(
        Guid assetId,
        string reportedBy,
        string description,
        IDateTimeProvider dateTimeProvider)
    {
        Id = Guid.NewGuid();
        AssetId = assetId;
        ReportedBy = reportedBy;
        Description = description;
        Status = AssetIssueStatus.Open;
        ReportedAt = dateTimeProvider.UtcNow;
    }

    public static AssetIssue Create(
        Guid assetId,
        string reportedBy,
        string description,
        IDateTimeProvider dateTimeProvider)
    {
        return new AssetIssue(assetId, reportedBy, description, dateTimeProvider);
    }

    public void StartProgress()
    {
        if (Status != AssetIssueStatus.Open)
            throw new InvalidStatusTransitionException(
                $"Cannot start progress on an issue in status '{Status}'.");

        Status = AssetIssueStatus.InProgress;
    }

    public void Resolve(IDateTimeProvider dateTimeProvider, string resolutionNotes)
    {
        if (Status != AssetIssueStatus.InProgress)
            throw new InvalidStatusTransitionException(
                $"Cannot resolve an issue in status '{Status}'.");

        Status = AssetIssueStatus.Resolved;
        ResolvedAt = dateTimeProvider.UtcNow;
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
