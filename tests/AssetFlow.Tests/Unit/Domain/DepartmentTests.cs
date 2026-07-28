using AssetFlow.Domain.Entities;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Domain;

public class DepartmentTests
{
    [Fact]
    public void Create_WithNameAndCode_ShouldInitializeAsActive()
    {
        var department = Department.Create("Engineering", "ENG");

        department.Id.Should().NotBeEmpty();
        department.Name.Should().Be("Engineering");
        department.Code.Should().Be("ENG");
        department.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "ENG")]
    [InlineData("   ", "ENG")]
    public void Create_WithEmptyName_ShouldThrow(string name, string code)
    {
        var act = () => Department.Create(name, code);

        act.Should().Throw<System.ArgumentException>()
            .WithMessage("*name*");
    }

    [Theory]
    [InlineData("Engineering", "")]
    [InlineData("Engineering", "   ")]
    public void Create_WithEmptyCode_ShouldThrow(string name, string code)
    {
        var act = () => Department.Create(name, code);

        act.Should().Throw<System.ArgumentException>()
            .WithMessage("*code*");
    }

    [Fact]
    public void Deactivate_WhenActive_ShouldSetIsActiveFalse()
    {
        var department = Department.Create("Engineering", "ENG");

        department.Deactivate();

        department.IsActive.Should().BeFalse();
    }
}