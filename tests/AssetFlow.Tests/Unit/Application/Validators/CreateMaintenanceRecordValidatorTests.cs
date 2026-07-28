using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

public class CreateMaintenanceRecordValidatorTests
{
    private readonly CreateMaintenanceRecordValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var cmd = new CreateMaintenanceRecordCommand(
            AssetId: Guid.NewGuid(),
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);
        var result = _validator.TestValidate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var cmd = new CreateMaintenanceRecordCommand(
            AssetId: Guid.Empty,
            Description: "Replace battery",
            PerformedBy: "tech-1",
            VendorId: null);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyDescription_ShouldFail(string description)
    {
        var cmd = new CreateMaintenanceRecordCommand(
            AssetId: Guid.NewGuid(),
            Description: description,
            PerformedBy: "tech-1",
            VendorId: null);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validate_WithEmptyPerformedBy_ShouldFail()
    {
        var cmd = new CreateMaintenanceRecordCommand(
            AssetId: Guid.NewGuid(),
            Description: "Replace battery",
            PerformedBy: " ",
            VendorId: null);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.PerformedBy);
    }
}