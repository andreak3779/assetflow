using AssetFlow.Domain.Entities;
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
        employee.EmployeeID.Should().NotBeEmpty();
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
        employee1.EmployeeID.Should().NotBe(employee2.EmployeeID);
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
        var originalId = employee.EmployeeID;
        var originalFirstName = employee.FirstName;
        var originalLastName = employee.LastName;
        var originalEmail = employee.Email;
        var originalNumber = employee.EmployeeNumber;

        // Act
        employee.Deactivate();

        // Assert
        employee.EmployeeID.Should().Be(originalId);
        employee.FirstName.Should().Be(originalFirstName);
        employee.LastName.Should().Be(originalLastName);
        employee.Email.Should().Be(originalEmail);
        employee.EmployeeNumber.Should().Be(originalNumber);
    }
}
