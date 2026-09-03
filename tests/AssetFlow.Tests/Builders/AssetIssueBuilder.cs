using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Fakes;

namespace AssetFlow.Tests.Builders;

public class AssetIssueBuilder
{
    private Guid _assetId = Guid.NewGuid();
    private Guid _reportedByEmployeeId = Guid.NewGuid();
    private string _title = "Laptop screen flickers";
    private string _description = "Laptop screen flickers intermittently";
    private IssuePriority _priority = IssuePriority.Medium;
    private FakeDateTimeProvider _clock = new();

    public AssetIssueBuilder ForAsset(Guid assetId) { _assetId = assetId; return this; }
    public AssetIssueBuilder WithReporter(Guid reportedByEmployeeId) { _reportedByEmployeeId = reportedByEmployeeId; return this; }
    public AssetIssueBuilder WithTitle(string title) { _title = title; return this; }
    public AssetIssueBuilder WithDescription(string description) { _description = description; return this; }
    public AssetIssueBuilder WithPriority(IssuePriority priority) { _priority = priority; return this; }
    public AssetIssueBuilder WithClock(FakeDateTimeProvider clock) { _clock = clock; return this; }

    public AssetIssue Build() =>
        AssetIssue.Create(_assetId, _reportedByEmployeeId, _title, _description, _priority, _clock);

    public AssetIssue BuildInProgress()
    {
        var issue = Build();
        issue.StartProgress();
        return issue;
    }

    public AssetIssue BuildResolved(string resolutionNotes = "Replaced display cable", string resolvedByUserId = "admin-user-1")
    {
        var issue = BuildInProgress();
        issue.Resolve(_clock, resolutionNotes, resolvedByUserId);
        return issue;
    }

    public AssetIssue BuildClosed()
    {
        var issue = BuildResolved();
        issue.Close(_clock);
        return issue;
    }
}