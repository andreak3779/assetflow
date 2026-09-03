using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using AssetFlow.Domain.Enums;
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
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "Laptop will not power on",
            Description: "Laptop screen flickers.",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithDescriptionShorterThan5Chars_ShouldFail()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "Laptop will not power on",
            Description: "abc",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validate_WithEmptyTitle_ShouldFail()
    {
        // P2.3: Title is required.
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "",
            Description: "Laptop screen flickers.",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_WithTitleLongerThan200Chars_ShouldFail()
    {
        // P2.3: Title bounded to 200 chars (matches the entity + configuration).
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: new string('x', 201),
            Description: "Laptop screen flickers.",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_WithPriorityOutOfRange_ShouldFail()
    {
        // P2.3: Priority must be a defined IssuePriority value. Cast a
        // bogus integer — FluentValidation's IsInEnum() rejects values
        // that aren't part of the enum's underlying range.
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "Laptop will not power on",
            Description: "Laptop screen flickers.",
            Priority: (IssuePriority)999);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Priority);
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.Empty,
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "Laptop will not power on",
            Description: "Laptop screen flickers.",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }

    [Fact]
    public void Validate_WithEmptyReportedByEmployeeId_ShouldFail()
    {
        // P2.3: ReportedByEmployeeId must not be Guid.Empty (matches the entity guard).
        var cmd = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: Guid.Empty,
            Title: "Laptop will not power on",
            Description: "Laptop screen flickers.",
            Priority: IssuePriority.Medium);
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.ReportedByEmployeeId);
    }
}