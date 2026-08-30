using AssetFlow.Domain.Entities;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Domain;

public class DepartmentTests
{
    [Fact]
    public void Create_ShouldInitializeAsActive()
    {
        var department = Department.Create("Engineering", "ENG");

        department.Id.Should().NotBeEmpty();
        department.Name.Should().Be("Engineering");
        department.Code.Should().Be("ENG");
        department.IsActive.Should().BeTrue();
        department.ManagerId.Should().BeNull("a freshly created department has no manager yet");
    }

    [Fact]
    public void Create_WithManagerId_ShouldRecordIt()
    {
        var managerId = Guid.NewGuid();
        var department = Department.Create("Engineering", "ENG", managerId);

        department.ManagerId.Should().Be(managerId);
    }

    [Fact]
    public void SetManager_ShouldReplaceExistingManager()
    {
        var department = Department.Create("Engineering", "ENG", Guid.NewGuid());
        var newManager = Guid.NewGuid();

        department.SetManager(newManager);

        department.ManagerId.Should().Be(newManager);
    }

    [Fact]
    public void SetManager_WithNull_ShouldClearManager()
    {
        var department = Department.Create("Engineering", "ENG", Guid.NewGuid());

        department.SetManager(null);

        department.ManagerId.Should().BeNull();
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