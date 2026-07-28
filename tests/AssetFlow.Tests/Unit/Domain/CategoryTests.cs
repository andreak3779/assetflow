using AssetFlow.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace AssetFlow.Tests.Unit.Domain;

public class CategoryTests
{
    [Fact]
    public void Create_ShouldReturnCategoryWithGeneratedIdAndProvidedValues()
    {
        // Arrange
        var name = "Laptops";
        var description = "Portable computers issued to employees.";

        // Act
        var category = Category.Create(name, description);

        // Assert
        category.Should().NotBeNull();
        category.Id.Should().NotBeEmpty();
        category.Name.Should().Be(name);
        category.Description.Should().Be(description);
        category.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalseWhilePreservingData()
    {
        // Arrange
        var category = Category.Create("Monitors", "External displays.");

        // Act
        category.Deactivate();

        // Assert
        category.IsActive.Should().BeFalse();
        category.Name.Should().Be("Monitors");
        category.Description.Should().Be("External displays.");
    }
}
