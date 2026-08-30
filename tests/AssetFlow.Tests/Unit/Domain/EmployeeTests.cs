using AssetFlow.Domain.Entities;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Tests.Builders;
using FluentAssertions;
using Xunit;

namespace AssetFlow.Tests.Unit.Domain;

public class EmployeeTests
{
    private static Employee CreateEmployee(
        string firstName = "John",
        string lastName = "Doe",
        string email = "john.doe@example.com")
    {
        return new EmployeeBuilder()
            .WithFirstName(firstName)
            .WithLastName(lastName)
            .WithEmail(email)
            .Build();
    }

    [Fact]
    public void Create_ShouldReturnEmployeeWithGeneratedId()
    {
        // Act
        var employee = CreateEmployee();

        // Assert
        employee.Should().NotBeNull();
        employee.Id.Should().NotBeEmpty();
        employee.EmployeeNumber.Value.Should().Be("EMP-00001");
        employee.FirstName.Should().Be("John");
        employee.LastName.Should().Be("Doe");
        employee.Email.Should().Be("john.doe@example.com");
        employee.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldGenerateUniqueIdsForEachEmployee()
    {
        // Act
        var employee1 = CreateEmployee("Jane", "Smith", "jane.smith@example.com");
        var employee2 = CreateEmployee("Bob", "Brown", "bob.brown@example.com");

        // Assert
        employee1.Id.Should().NotBe(employee2.Id);
    }

    [Fact]
    public void Create_WithNullEmployeeNumber_ShouldThrowArgumentNullException()
    {
        var act = () => Employee.Create("John", "Doe", "john@example.com", null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var employee = CreateEmployee("Alice", "Johnson", "alice.johnson@example.com");

        // Act
        employee.Deactivate();

        // Assert
        employee.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_ShouldKeepEmployeeDataIntact()
    {
        // Arrange
        var employee = CreateEmployee("Mike", "Davis", "mike.davis@example.com");
        var originalId = employee.Id;
        var originalFirstName = employee.FirstName;
        var originalLastName = employee.LastName;
        var originalEmail = employee.Email;
        var originalNumber = employee.EmployeeNumber;

        // Act
        employee.Deactivate();

        // Assert
        employee.Id.Should().Be(originalId);
        employee.FirstName.Should().Be(originalFirstName);
        employee.LastName.Should().Be(originalLastName);
        employee.Email.Should().Be(originalEmail);
        employee.EmployeeNumber.Should().Be(originalNumber);
    }

    [Fact]
    public void Create_WithDepartmentId_ShouldRecordIt()
    {
        var departmentId = Guid.NewGuid();

        var employee = new EmployeeBuilder()
            .WithDepartment(departmentId)
            .Build();

        employee.DepartmentId.Should().Be(departmentId);
    }

    [Fact]
    public void Create_WithManagerId_ShouldRecordIt()
    {
        var managerId = Guid.NewGuid();

        var employee = new EmployeeBuilder()
            .WithManager(managerId)
            .Build();

        employee.ManagerId.Should().Be(managerId);
    }

    [Fact]
    public void Create_WithoutOrgLinks_ShouldHaveNullDepartmentAndManager()
    {
        var employee = CreateEmployee();

        employee.DepartmentId.Should().BeNull();
        employee.ManagerId.Should().BeNull();
    }

    [Fact]
    public void SetManager_WhenManagerIdEqualsOwnId_ShouldThrowArgumentException()
    {
        // P2.2: self-management rejected at the domain layer so the
        // GetDirectReportsAsync query can never produce a cycle. The
        // Create(...) factory enforces the same rule on initial
        // assignment; SetManager re-asserts it on reassignment (e.g. when
        // an admin later edits an employee's manager via the API).
        var employee = CreateEmployee();

        var act = () => employee.SetManager(employee.Id);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot manage themselves*");
    }

    [Fact]
    public void SetManager_WithDifferentEmployeeId_ShouldRecordIt()
    {
        var employee = CreateEmployee();
        var newManagerId = Guid.NewGuid();

        employee.SetManager(newManagerId);

        employee.ManagerId.Should().Be(newManagerId);
    }

    [Fact]
    public void SetManager_WithNull_ShouldClearManager()
    {
        var employee = new EmployeeBuilder()
            .WithManager(Guid.NewGuid())
            .Build();

        employee.SetManager(null);

        employee.ManagerId.Should().BeNull();
    }
}
