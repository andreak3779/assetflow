namespace AssetFlow.Tests.Unit.Domain;

using AssetFlow.Domain.ValueObjects;
using FluentAssertions;

public class EmployeeNumberTests
{
    [Fact]
    public void Create_WhenValidNumber_ShouldReturnInstanceWithValue()
    {
        var employeeNumber = EmployeeNumber.Create("EMP-00001");

        employeeNumber.Should().NotBeNull();
        employeeNumber.Value.Should().Be("EMP-00001");
    }

    // --- Null / Empty / Whitespace ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenValueIsNullEmptyOrWhitespace_ShouldThrowArgumentException(string? value)
    {
        var act = () => EmployeeNumber.Create(value!);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Employee number cannot be null or empty.*");
    }

    // --- Invalid format ---

    [Theory]
    [InlineData("EMP-1234")]      // too few digits
    [InlineData("EMP-123456")]    // too many digits
    [InlineData("EMP-ABCDE")]     // non-digit characters
    [InlineData("emp-12345")]     // lowercase prefix
    [InlineData("EMP12345")]      // missing dash
    [InlineData("AST-12345")]     // wrong prefix
    [InlineData("EMP-12 45")]     // contains space
    public void Create_WhenFormatIsInvalid_ShouldThrowArgumentException(string value)
    {
        var act = () => EmployeeNumber.Create(value);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Invalid employee number format. Expected format: EMP-XXXXX where X is a digit.*");
    }

    [Fact]
    public void Create_WhenValidNumberWithBoundaryDigits_ShouldReturnInstance()
    {
        var employeeNumber = EmployeeNumber.Create("EMP-99999");

        employeeNumber.Value.Should().Be("EMP-99999");
    }
}