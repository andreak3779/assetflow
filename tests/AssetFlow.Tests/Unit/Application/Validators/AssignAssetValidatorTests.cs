using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

public class AssignAssetValidatorTests
{
    private readonly AssignAssetValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var cmd = new AssignAssetCommand(Guid.NewGuid(), Guid.NewGuid(), "user-1");
        var result = _validator.TestValidate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var cmd = new AssignAssetCommand(Guid.Empty, Guid.NewGuid(), "user-1");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }

    [Fact]
    public void Validate_WithEmptyEmployeeId_ShouldFail()
    {
        var cmd = new AssignAssetCommand(Guid.NewGuid(), Guid.Empty, "user-1");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.EmployeeId);
    }

    [Fact]
    public void Validate_WithEmptyUserId_ShouldFail()
    {
        var cmd = new AssignAssetCommand(Guid.NewGuid(), Guid.NewGuid(), " ");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.AssignedByUserId);
    }
}