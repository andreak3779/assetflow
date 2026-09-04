using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// P2 close-out: validator tests for <see cref="UpdateVendorValidator"/>.
/// </summary>
public class UpdateVendorValidatorTests
{
    private readonly UpdateVendorValidator _validator = new();

    private UpdateVendorCommand ValidCommand() => new(
        VendorId: Guid.NewGuid(),
        Name: "Dell",
        ContactEmail: "sales@dell.example.com",
        Phone: "+1-800-DELL-123");

    [Fact]
    public void Should_Pass_ForValidCommand()
    {
        var result = _validator.Validate(ValidCommand());
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Fail_WhenNameEmpty(string name)
    {
        var cmd = ValidCommand() with { Name = name };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Should_Fail_WhenContactEmailInvalid(string email)
    {
        var cmd = ValidCommand() with { ContactEmail = email };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "ContactEmail");
    }

    [Fact]
    public void Should_Fail_WhenVendorIdEmpty()
    {
        var cmd = ValidCommand() with { VendorId = Guid.Empty };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "VendorId");
    }

    [Fact]
    public void Should_Pass_WhenPhoneEmpty()
    {
        // Phone is optional (the entity treats null/empty as "").
        var cmd = ValidCommand() with { Phone = "" };
        var result = _validator.Validate(cmd);
        result.IsValid.Should().BeTrue();
    }
}
