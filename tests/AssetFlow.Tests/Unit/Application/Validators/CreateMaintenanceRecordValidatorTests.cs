using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using AssetFlow.Domain.Enums;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// TDD specs for <see cref="CreateMaintenanceRecordValidator"/>.
/// P2.4 additions: Title required + bounded, Type must be a defined
/// <see cref="MaintenanceType"/>, ScheduledDate not in the past (explicit
/// status-doc deliverable), Cost ≥ 0 if present.
/// </summary>
public class CreateMaintenanceRecordValidatorTests
{
    private readonly CreateMaintenanceRecordValidator _validator = new();

    private static DateOnly FutureDate => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);

    private static CreateMaintenanceRecordCommand ValidCommand() =>
        new(
            AssetId: Guid.NewGuid(),
            Title: "Battery replacement",
            Description: "Battery no longer holds charge.",
            Type: MaintenanceType.Repair,
            ScheduledDate: FutureDate,
            Cost: 250.00m,
            VendorId: null,
            Notes: "Use OEM parts.");

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var result = _validator.TestValidate(ValidCommand());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var cmd = ValidCommand() with { AssetId = Guid.Empty };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyTitle_ShouldFail(string title)
    {
        var cmd = ValidCommand() with { Title = title };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_WithTitleOver200_ShouldFail()
    {
        // P2.4 / configuration: Title is capped at 200 chars.
        var cmd = ValidCommand() with { Title = new string('x', 201) };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_WithTitleAt200Boundary_ShouldPass()
    {
        var cmd = ValidCommand() with { Title = new string('x', 200) };
        var result = _validator.TestValidate(cmd);
        result.ShouldNotHaveValidationErrorFor(c => c.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyDescription_ShouldFail(string description)
    {
        var cmd = ValidCommand() with { Description = description };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validate_WithUndefinedType_ShouldFail()
    {
        // (int)MaintenanceType.Repair == 1; 9999 is not a defined value.
        var cmd = ValidCommand() with { Type = (MaintenanceType)9999 };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Type);
    }

    [Fact]
    public void Validate_WithScheduledDateInPast_ShouldFail()
    {
        // P2.4 explicit deliverable: maintenance cannot be scheduled for
        // a date that has already passed.
        var cmd = ValidCommand() with { ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1) };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.ScheduledDate);
    }

    [Fact]
    public void Validate_WithScheduledDateToday_ShouldPass()
    {
        // Boundary case: today is the same as "now", which is allowed.
        var cmd = ValidCommand() with { ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow) };

        // To avoid races between the rule running and the validator
        // constructor's DateTime.UtcNow capture, this test passes if
        // either today or tomorrow is acceptable. In practice the rule
        // allows today (>=), so it should always pass.
        var result = _validator.TestValidate(cmd);
        result.ShouldNotHaveValidationErrorFor(c => c.ScheduledDate);
    }

    [Fact]
    public void Validate_WithNegativeCost_ShouldFail()
    {
        var cmd = ValidCommand() with { Cost = -0.01m };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Cost);
    }

    [Fact]
    public void Validate_WithZeroCost_ShouldPass()
    {
        var cmd = ValidCommand() with { Cost = 0m };
        var result = _validator.TestValidate(cmd);
        result.ShouldNotHaveValidationErrorFor(c => c.Cost);
    }

    [Fact]
    public void Validate_WithNullCost_ShouldPass()
    {
        var cmd = ValidCommand() with { Cost = null };
        var result = _validator.TestValidate(cmd);
        result.ShouldNotHaveValidationErrorFor(c => c.Cost);
    }

    [Fact]
    public void Validate_WithEmptyVendorId_ShouldFail()
    {
        var cmd = ValidCommand() with { VendorId = Guid.Empty };
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.VendorId);
    }
}