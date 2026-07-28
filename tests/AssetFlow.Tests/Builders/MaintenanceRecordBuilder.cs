using AssetFlow.Domain.Entities;
using AssetFlow.Tests.Fakes;

namespace AssetFlow.Tests.Builders;

public class MaintenanceRecordBuilder
{
    private Guid _assetId = Guid.NewGuid();
    private string _description = "Battery replacement";
    private string _performedBy = "tech-user";
    private FakeDateTimeProvider _clock = new();

    public MaintenanceRecordBuilder ForAsset(Guid assetId) { _assetId = assetId; return this; }
    public MaintenanceRecordBuilder WithDescription(string description) { _description = description; return this; }
    public MaintenanceRecordBuilder WithPerformedBy(string performedBy) { _performedBy = performedBy; return this; }
    public MaintenanceRecordBuilder WithClock(FakeDateTimeProvider clock) { _clock = clock; return this; }

    public MaintenanceRecord Build() =>
        MaintenanceRecord.Create(_assetId, _description, _performedBy, _clock);

    public MaintenanceRecord BuildCompleted(string resolutionNotes = "Replaced battery successfully")
    {
        var record = Build();
        record.Complete(_clock, resolutionNotes);
        return record;
    }

    public MaintenanceRecord BuildCancelled(string reason = "Asset no longer needs service")
    {
        var record = Build();
        record.Cancel(_clock, reason);
        return record;
    }
}