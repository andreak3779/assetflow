namespace AssetFlow.Tests.Unit.Domain;


using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Tests.Builders;
using FluentAssertions;


public class AssetTests
{

    // Helper — build a valid available asset
    private static Asset CreateAvailableAsset(string tag = "AST-00001") {
       return new AssetBuilder().WithTag(tag).WithName("Test Laptop").Build();
}
    [Fact]
    public void AssignTo_WhenAvailable_ShouldSetStatusToAssigned()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        asset.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact]
    public void AssignTo_WhenAlreadyAssigned_ShouldThrowAssetAlreadyAssignedException()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        var act = () => asset.AssignTo(Guid.NewGuid());
        act.Should().Throw<AssetAlreadyAssignedException>();
    }

    [Fact]
    public void AssignTo_WhenUnderMaintenance_ShouldThrowAssetNotAvailableException()
    {
        var asset = CreateAvailableAsset();
        asset.SendToMaintenance();
        var act = () => asset.AssignTo(Guid.NewGuid());
        act.Should().Throw<AssetNotAvailableException>();
    }

    // --- Return ---

    [Fact]
    public void Return_WhenAssigned_ShouldSetStatusToAvailable()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        asset.Return();
        asset.Status.Should().Be(AssetStatus.Available);
    }

    [Fact]
    public void Return_WhenNotAssigned_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.Return();
        act.Should().Throw<InvalidStatusTransitionException>();
    }

    // --- Retire ---

    [Fact]
    public void Retire_WhenAvailable_ShouldSetStatusToRetired()
    {
        var asset = CreateAvailableAsset();
        asset.Retire();
        asset.Status.Should().Be(AssetStatus.Retired);
    }

    [Fact]
    public void Retire_WhenAssigned_ShouldThrowAssetCurrentlyAssignedException()
    {
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        var act = () => asset.Retire();
        act.Should().Throw<AssetCurrentlyAssignedException>();
    }

    [Fact]
    public void Retire_WhenUnderMaintenance_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        asset.SendToMaintenance();
        var act = () => asset.Retire();
        act.Should().Throw<InvalidStatusTransitionException>();
    }

    // --- Dispose ---

    [Fact]
    public void Dispose_WhenRetired_ShouldSetStatusToDisposed()
    {
        var asset = CreateAvailableAsset();
        asset.Retire();
        asset.Dispose();
        asset.Status.Should().Be(AssetStatus.Disposed);
    }

    [Fact]
    public void Dispose_WhenNotRetired_ShouldThrowInvalidStatusTransitionException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.Dispose();
        act.Should().Throw<InvalidStatusTransitionException>();
    }
}

internal static class AssetTestExtensions
{
    public static void SendToMaintenance(this Asset asset)
    {
        var property = typeof(Asset).GetProperty(
            "Status",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var setter = property?.GetSetMethod(nonPublic: true);
        setter?.Invoke(asset, new object[] { AssetStatus.UnderMaintenance });
    }
}
