using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Builders;

public class AssetAssignmentBuilder
{
    private Guid _id = Guid.NewGuid();
    private Guid _assetId = Guid.NewGuid();
    private Guid _employeeId = Guid.NewGuid();
    private string _assignedBy = "test-user";
    private string? _notes = null;
    private FakeDateTimeProvider _clock = new();
    public AssetAssignmentBuilder ForAsset(Guid id)
    {
        _assetId = id;
        return this;
    }
    public AssetAssignmentBuilder ForEmployee(Guid id)
    {
        _employeeId = id;
        return this;
    }
    public AssetAssignmentBuilder ForAssignedBy(string userId)
    {
        _assignedBy = userId;
        return this;
    }
    public AssetAssignmentBuilder WithNotes(string notes)
    {
        _notes = notes;
        return this;
    }
    public AssetAssignmentBuilder WithClock( FakeDateTimeProvider clock)
    {
        _clock = clock;
        return this;
    }

    public AssetAssignment Build() =>
    AssetAssignment.Create(_assetId, _employeeId, _assignedBy, _clock, _notes);
    public AssetAssignment BuildClosed()
    {
        var a = Build();
        a.Return("return-user", _clock);
        return a;
    }
}