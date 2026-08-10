using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// TDD specs for <see cref="CreateEmployeeValidator"/>.
/// </summary>
public class CreateEmployeeValidatorTests
{
    private readonly CreateEmployeeValidator _validator = new();

    private static CreateEmployeeCommand ValidCommand() =>
        new(
            EmployeeNumber: "EMP-00001",
            FirstName: "Jane",
            LastName: "Doe",
            Email: "jane.doe@example.com");

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveAnyErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("BADFORMAT")]
    [InlineData("EMP-1")]
    [InlineData("EMP-123456")]
    [InlineData("emp-00001")]
    public void Validate_WithInvalidEmployeeNumber_ShouldFail(string employeeNumber)
    {
        var result = _validator.TestValidate(ValidCommand() with { EmployeeNumber = employeeNumber });

        result.ShouldHaveValidationErrorFor(c => c.EmployeeNumber);
    }

    [Fact]
    public void Validate_WithBlankFirstName_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { FirstName = "" });

        result.ShouldHaveValidationErrorFor(c => c.FirstName);
    }

    [Fact]
    public void Validate_WithBlankLastName_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { LastName = " " });

        result.ShouldHaveValidationErrorFor(c => c.LastName);
    }

    [Fact]
    public void Validate_WithBlankEmail_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { Email = "" });

        result.ShouldHaveValidationErrorFor(c => c.Email);
    }
}