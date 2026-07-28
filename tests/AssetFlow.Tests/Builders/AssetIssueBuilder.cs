using AssetFlow.Domain.Entities;
using AssetFlow.Tests.Fakes;

namespace AssetFlow.Tests.Builders;

public class AssetIssueBuilder
{
    private Guid _assetId = Guid.NewGuid();
    private string _reportedBy = "employee-user";
    private string _description = "Laptop screen flickers intermittently";
    private FakeDateTimeProvider _clock = new();

    public AssetIssueBuilder ForAsset(Guid assetId) { _assetId = assetId; return this; }
    public AssetIssueBuilder WithReporter(string reportedBy) { _reportedBy = reportedBy; return this; }
    public AssetIssueBuilder WithDescription(string description) { _description = description; return this; }
    public AssetIssueBuilder WithClock(FakeDateTimeProvider clock) { _clock = clock; return this; }

    public AssetIssue Build() =>
        AssetIssue.Create(_assetId, _reportedBy, _description, _clock);

    public AssetIssue BuildInProgress()
    {
        var issue = Build();
        issue.StartProgress();
        return issue;
    }

    public AssetIssue BuildResolved(string resolutionNotes = "Replaced display cable")
    {
        var issue = BuildInProgress();
        issue.Resolve(_clock, resolutionNotes);
        return issue;
    }

    public AssetIssue BuildClosed()
    {
        var issue = BuildResolved();
        issue.Close(_clock);
        return issue;
    }
}