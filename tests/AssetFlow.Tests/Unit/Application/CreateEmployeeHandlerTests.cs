using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateEmployeeHandler"/>.
/// </summary>
public class CreateEmployeeHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<CreateEmployeeCommand, Guid> CreateHandler() =>
        new CreateEmployeeHandler(_uow);

    [Fact]
    public async Task Handle_WithValidData_ShouldAddEmployeeAndReturnNewId()
    {
        var command = new CreateEmployeeCommand(
            EmployeeNumber: "EMP-00010",
            FirstName: "Jane",
            LastName: "Doe",
            Email: "jane.doe@example.com");

        var id = await CreateHandler().Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.Employees.All.Should().HaveCount(1);
        var employee = _uow.Employees.All.Single();
        employee.Id.Should().NotBeEmpty();
        employee.EmployeeNumber.Value.Should().Be("EMP-00010");
        employee.FirstName.Should().Be("Jane");
        employee.LastName.Should().Be("Doe");
        employee.Email.Should().Be("jane.doe@example.com");
        employee.IsActive.Should().BeTrue();
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithBlankFirstName_ShouldThrowArgumentExceptionAndNotSave()
    {
        var command = new CreateEmployeeCommand(
            EmployeeNumber: "EMP-00011",
            FirstName: "",
            LastName: "Doe",
            Email: "jane.doe@example.com");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Employees.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithBlankEmail_ShouldThrowArgumentExceptionAndNotSave()
    {
        var command = new CreateEmployeeCommand(
            EmployeeNumber: "EMP-00012",
            FirstName: "Jane",
            LastName: "Doe",
            Email: " ");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WithInvalidEmployeeNumberFormat_ShouldThrowArgumentExceptionAndNotSave()
    {
        var command = new CreateEmployeeCommand(
            EmployeeNumber: "BAD",
            FirstName: "Jane",
            LastName: "Doe",
            Email: "jane.doe@example.com");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Employees.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithDepartmentAndManagerIds_ShouldRecordThemOnEmployee()
    {
        // P2.2: optional org-structure FKs flow through to the entity.
        var departmentId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var command = new CreateEmployeeCommand(
            EmployeeNumber: "EMP-00020",
            FirstName: "Sub",
            LastName: "Ordinate",
            Email: "sub@example.com",
            DepartmentId: departmentId,
            ManagerId: managerId);

        await CreateHandler().Handle(command, default);

        var saved = _uow.Employees.All.Single();
        saved.DepartmentId.Should().Be(departmentId);
        saved.ManagerId.Should().Be(managerId);
    }
}