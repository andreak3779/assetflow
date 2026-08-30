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

    // --- AssignTo: parameter is load-bearing (bug #1 stronger fix) ---

    [Fact]
    public void AssignTo_WhenAvailable_ShouldRecordEmployeeIdOnAsset()
    {
        var asset = CreateAvailableAsset();
        var employeeId = Guid.NewGuid();
        asset.AssignTo(employeeId);
        asset.AssignedToEmployeeId.Should().Be(employeeId);
    }

    [Fact]
    public void AssignTo_WithEmptyEmployeeId_ShouldThrowArgumentException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.AssignTo(Guid.Empty);
        act.Should().Throw<ArgumentException>().WithMessage("*EmployeeId*");
    }

    [Fact]
    public void Return_WhenAssigned_ShouldClearEmployeeId()
    {
        var asset = CreateAvailableAsset();
        var employeeId = Guid.NewGuid();
        asset.AssignTo(employeeId);
        asset.Return();
        asset.AssignedToEmployeeId.Should().BeNull();
    }

    // --- SendToMaintenance: cannot bypass active assignment (bug #2) ---

    [Fact]
    public void SendToMaintenance_WhenAssigned_ShouldThrowAssetNotAvailableException()
    {
        // The one-active-assignment rule: you must close the active assignment
        // (via ReturnAssetHandler) before an asset can be sent to maintenance.
        // The previous code allowed this transition, which would have left the
        // asset UnderMaintenance while an AssetAssignment row still had
        // ReturnedAt == null.
        var asset = CreateAvailableAsset();
        asset.AssignTo(Guid.NewGuid());
        var act = () => asset.SendToMaintenance();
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

    // --- UpdateDetails ---

    [Fact]
    public void UpdateDetails_WithAllFields_ShouldPopulateAsset()
    {
        var asset = CreateAvailableAsset();
        var categoryId = Guid.NewGuid();
        var purchaseDate = DateTimeOffset.UtcNow.AddYears(-1);
        var warranty = new DateOnly(DateTime.UtcNow.Year + 2, 1, 15);

        asset.UpdateDetails(
            name: "Renamed Laptop",
            vendorId: Guid.NewGuid(),
            categoryId: categoryId,
            serialNumber: "SN-12345",
            model: "Latitude 5540",
            description: "Refurbished unit",
            purchaseDate: purchaseDate,
            purchaseCost: 1299.00m,
            warrantyExpiry: warranty,
            notes: "Refurbished");

        asset.Name.Should().Be("Renamed Laptop");
        asset.CategoryId.Should().Be(categoryId);
        asset.SerialNumber.Should().Be("SN-12345");
        asset.Model.Should().Be("Latitude 5540");
        asset.Description.Should().Be("Refurbished unit");
        asset.PurchaseDate.Should().Be(purchaseDate);
        asset.PurchaseCost.Should().Be(1299.00m);
        asset.WarrantyExpiry.Should().Be(warranty);
        asset.Notes.Should().Be("Refurbished");
    }

    [Fact]
    public void UpdateDetails_WithBlankName_ShouldThrowArgumentException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.UpdateDetails(
            name: " ",
            vendorId: null,
            categoryId: Guid.NewGuid(),
            serialNumber: null, model: null,
            description: null,
            purchaseDate: null, purchaseCost: null,
            warrantyExpiry: null, notes: null);
        act.Should().Throw<ArgumentException>().WithMessage("*Name*");
    }

    [Fact]
    public void UpdateDetails_WithEmptyCategoryId_ShouldThrowArgumentException()
    {
        var asset = CreateAvailableAsset();
        var act = () => asset.UpdateDetails(
            name: "Laptop",
            vendorId: null,
            categoryId: Guid.Empty,
            serialNumber: null, model: null,
            description: null,
            purchaseDate: null, purchaseCost: null,
            warrantyExpiry: null, notes: null);
        act.Should().Throw<ArgumentException>().WithMessage("*CategoryId*");
    }

    [Fact]
    public void UpdateDetails_ShouldNotChangeStatus()
    {
        var asset = CreateAvailableAsset();
        var originalStatus = asset.Status;

        asset.UpdateDetails(
            name: "Laptop",
            vendorId: null,
            categoryId: Guid.NewGuid(),
            serialNumber: null, model: null,
            description: null,
            purchaseDate: null, purchaseCost: null,
            warrantyExpiry: null, notes: null);

        asset.Status.Should().Be(originalStatus);
    }
}
