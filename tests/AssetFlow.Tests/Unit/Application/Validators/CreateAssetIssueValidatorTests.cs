using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

public class CreateAssetIssueValidatorTests
{
    private readonly CreateAssetIssueValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedBy: "employee-7",
            Description: "Laptop screen flickers.");
        var result = _validator.TestValidate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithDescriptionShorterThan5Chars_ShouldFail()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedBy: "employee-7",
            Description: "abc");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validate_WithEmptyReportedBy_ShouldFail()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedBy: "",
            Description: "Laptop screen flickers.");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.ReportedBy);
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.Empty,
            ReportedBy: "employee-7",
            Description: "Laptop screen flickers.");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }
}