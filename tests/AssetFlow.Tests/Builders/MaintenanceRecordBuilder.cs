using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Fakes;

namespace AssetFlow.Tests.Builders;

public class MaintenanceRecordBuilder
{
    private Guid _assetId = Guid.NewGuid();
    private string _title = "Battery replacement";
    private string _description = "Replace the battery that no longer holds charge.";
    private MaintenanceType _type = MaintenanceType.Repair;
    private string _loggedByUserId = FakeUserContext.DefaultUserId;
    private Guid? _vendorId;
    private decimal? _cost;
    private DateOnly _scheduledDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
    private FakeDateTimeProvider _clock = new();

    public MaintenanceRecordBuilder ForAsset(Guid assetId) { _assetId = assetId; return this; }
    public MaintenanceRecordBuilder WithTitle(string title) { _title = title; return this; }
    public MaintenanceRecordBuilder WithDescription(string description) { _description = description; return this; }
    public MaintenanceRecordBuilder WithType(MaintenanceType type) { _type = type; return this; }
    public MaintenanceRecordBuilder WithLoggedByUserId(string id) { _loggedByUserId = id; return this; }
    public MaintenanceRecordBuilder WithVendor(Guid? vendorId) { _vendorId = vendorId; return this; }
    public MaintenanceRecordBuilder WithCost(decimal? cost) { _cost = cost; return this; }
    public MaintenanceRecordBuilder WithScheduledDate(DateOnly date) { _scheduledDate = date; return this; }
    public MaintenanceRecordBuilder WithClock(FakeDateTimeProvider clock) { _clock = clock; return this; }

    public MaintenanceRecord Build() =>
        MaintenanceRecord.Create(
            _assetId,
            _title,
            _description,
            _type,
            _loggedByUserId,
            _vendorId,
            _cost,
            _scheduledDate);

    public MaintenanceRecord BuildInProgress()
    {
        var record = Build();
        record.StartProgress();
        return record;
    }

    public MaintenanceRecord BuildCompleted(string resolutionNotes = "Replaced battery successfully")
    {
        var record = Build();
        record.Complete(_clock, resolutionNotes);
        return record;
    }

    public MaintenanceRecord BuildCancelled(string reason = "Asset no longer needs service")
    {
        var record = Build();
        record.Cancel(reason);
        return record;
    }
}