using AssetFlow.Domain.Entities;
using AssetFlow.Tests.Builders;
using FluentAssertions;
using Xunit;

namespace AssetFlow.Tests.Unit.Domain;

public class VendorTests
{
    private static Vendor CreateVendor(
        string name = "Dell Technologies",
        string contactEmail = "sales@dell.example.com",
        string phone = "+1-800-DELL-123")
    {
        return new VendorBuilder()
            .WithName(name)
            .WithContactEmail(contactEmail)
            .WithPhone(phone)
            .Build();
    }

    [Fact]
    public void Create_WithValidData_ShouldReturnVendorWithGeneratedId()
    {
        // Act
        var vendor = CreateVendor();

        // Assert
        vendor.Should().NotBeNull();
        vendor.Id.Should().NotBeEmpty();
        vendor.Name.Should().Be("Dell Technologies");
        vendor.ContactEmail.Should().Be("sales@dell.example.com");
        vendor.Phone.Should().Be("+1-800-DELL-123");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithNullOrEmptyName_ShouldThrowArgumentException(string? name)
    {
        // Act
        var act = () => Vendor.Create(name!, "sales@dell.example.com", "+1-800-DELL-123");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@dot")]
    [InlineData("@no-local-part.com")]
    public void Create_WithInvalidContactEmail_ShouldThrowArgumentException(string email)
    {
        // Act
        var act = () => Vendor.Create("Dell Technologies", email, "+1-800-DELL-123");

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
