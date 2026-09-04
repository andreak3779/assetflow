using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using AssetFlow.Domain.Enums;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// P2 close-out: validator tests for <see cref="UpdateMaintenanceValidator"/>.
/// Mirrors the create-path tests minus the AssetId rule.
/// </summary>
public class UpdateMaintenanceValidatorTests
{
    private readonly UpdateMaintenanceValidator _validator = new();

    private UpdateMaintenanceCommand ValidCommand() => new(
        MaintenanceRecordId: Guid.NewGuid(),
        Title: "Battery replacement",
        Description: "Replace the battery",
        Type: MaintenanceType.Repair,
        VendorId: null,
        Cost: null,
        ScheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7),
        Notes: null);

    [Fact]
    public void Should_Pass_ForValidCommand()
    {
        var result = _validator.Validate(ValidCommand());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_Fail_WhenMaintenanceRecordIdEmpty()
    {
        var cmd = ValidCommand() with { MaintenanceRecordId = Guid.Empty };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MaintenanceRecordId");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Fail_WhenTitleEmpty(string title)
    {
        var cmd = ValidCommand() with { Title = title };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Title");
    }

    [Fact]
    public void Should_Fail_WhenTitleTooLong()
    {
        var cmd = ValidCommand() with { Title = new string('x', 201) };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Title");
    }

    [Fact]
    public void Should_Fail_WhenDescriptionEmpty()
    {
        var cmd = ValidCommand() with { Description = "" };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    [Fact]
    public void Should_Fail_WhenTypeInvalid()
    {
        var cmd = ValidCommand() with { Type = (MaintenanceType)999 };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Type");
    }

    [Fact]
    public void Should_Fail_WhenScheduledDateInPast()
    {
        var cmd = ValidCommand() with { ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1) };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "ScheduledDate");
    }

    [Fact]
    public void Should_Fail_WhenCostNegative()
    {
        var cmd = ValidCommand() with { Cost = -1m };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Cost");
    }

    [Fact]
    public void Should_Fail_WhenVendorIdEmpty()
    {
        var cmd = ValidCommand() with { VendorId = Guid.Empty };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "VendorId");
    }
}
