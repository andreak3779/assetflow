using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Entities;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="GetAssignmentsByDepartmentReportHandler"/>.
/// Joins Departments × Employees × ActiveAssignments. Read-only — never
/// calls SaveChanges.
/// </summary>
public class GetAssignmentsByDepartmentReportHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<GetAssignmentsByDepartmentReportQuery, AssignmentsByDepartmentReportDto> CreateHandler() =>
        new GetAssignmentsByDepartmentReportHandler(_uow);

    private static Department NewDepartment(string name, string code = "DEPT")
        => Department.Create(name, code);

    [Fact]
    public async Task Handle_WithNoDepartments_ShouldReturnEmptyReport()
    {
        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Should().BeEmpty();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WithEmptyOrg_ShouldReturnOneRowPerDepartmentWithZeroes()
    {
        var engineering = NewDepartment("Engineering", "ENG");
        var finance = NewDepartment("Finance", "FIN");
        await _uow.Departments.AddAsync(engineering);
        await _uow.Departments.AddAsync(finance);

        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().AllSatisfy(r =>
        {
            r.ActiveAssignments.Should().Be(0);
            r.Headcount.Should().Be(0);
        });
        // Departments with no employees still appear (chart legend completeness).
        result.Rows.Select(r => r.DepartmentId).Should().BeEquivalentTo(new[] { engineering.Id, finance.Id });
    }

    [Fact]
    public async Task Handle_WithMixedHeadcountAndAssignments_ShouldReturnCorrectCounts()
    {
        // 2 departments, 4 employees, 3 active assignments across 2 employees.
        var engineering = NewDepartment("Engineering", "ENG");
        var finance = NewDepartment("Finance", "FIN");
        await _uow.Departments.AddAsync(engineering);
        await _uow.Departments.AddAsync(finance);

        // Engineering: 3 employees, 1 of whom has 2 active assignments.
        var eng1 = new EmployeeBuilder().WithFirstName("Alice").WithEmployeeNumber("EMP-00001").WithDepartment(engineering.Id).Build();
        var eng2 = new EmployeeBuilder().WithFirstName("Bob").WithEmployeeNumber("EMP-00002").WithDepartment(engineering.Id).Build();
        var eng3 = new EmployeeBuilder().WithFirstName("Carol").WithEmployeeNumber("EMP-00003").WithDepartment(engineering.Id).Build();
        await _uow.Employees.AddAsync(eng1);
        await _uow.Employees.AddAsync(eng2);
        await _uow.Employees.AddAsync(eng3);

        // Finance: 1 employee, 1 active assignment.
        var fin1 = new EmployeeBuilder().WithFirstName("Dave").WithEmployeeNumber("EMP-00004").WithDepartment(finance.Id).Build();
        await _uow.Employees.AddAsync(fin1);

        // Active assignments: 2 for eng1, 1 for fin1.
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(eng1.Id).Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(eng1.Id).Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(fin1.Id).Build());

        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Should().HaveCount(2);
        var eng = result.Rows.Single(r => r.DepartmentId == engineering.Id);
        eng.DepartmentName.Should().Be("Engineering");
        eng.Headcount.Should().Be(3);
        eng.ActiveAssignments.Should().Be(2);

        var fin = result.Rows.Single(r => r.DepartmentId == finance.Id);
        fin.DepartmentName.Should().Be("Finance");
        fin.Headcount.Should().Be(1);
        fin.ActiveAssignments.Should().Be(1);

        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldNotCountClosedAssignmentsAsActive()
    {
        var engineering = NewDepartment("Engineering", "ENG");
        await _uow.Departments.AddAsync(engineering);

        var emp = new EmployeeBuilder().WithFirstName("Alice").WithDepartment(engineering.Id).Build();
        await _uow.Employees.AddAsync(emp);

        // One active + one closed (returned) assignment. Only the active
        // one should be counted.
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(emp.Id).Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(emp.Id).BuildClosed());

        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Single().ActiveAssignments.Should().Be(1);
    }

    [Fact]
    public async Task Handle_ShouldExcludeEmployeesWithNullDepartmentFromAllRows()
    {
        // Employees with null DepartmentId don't belong to any department
        // and must not appear in any row's Headcount or ActiveAssignments.
        var engineering = NewDepartment("Engineering", "ENG");
        await _uow.Departments.AddAsync(engineering);

        var deptEmp = new EmployeeBuilder().WithFirstName("Alice").WithDepartment(engineering.Id).Build();
        await _uow.Employees.AddAsync(deptEmp);

        // noDeptEmp is built with no WithDepartment call → DepartmentId = null.
        var noDeptEmp = new EmployeeBuilder().WithFirstName("Bob").Build();
        await _uow.Employees.AddAsync(noDeptEmp);

        // The "no-department" employee has an active assignment, but it
        // doesn't belong to any department — must not show up in any row.
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForAsset(Guid.NewGuid()).ForEmployee(noDeptEmp.Id).Build());

        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Should().HaveCount(1);
        result.Rows[0].Headcount.Should().Be(1);
        result.Rows[0].ActiveAssignments.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldReturnRowsOrderedByDepartmentName()
    {
        await _uow.Departments.AddAsync(NewDepartment("Zeta"));
        await _uow.Departments.AddAsync(NewDepartment("Alpha"));
        await _uow.Departments.AddAsync(NewDepartment("Mike"));

        var result = await CreateHandler().Handle(new GetAssignmentsByDepartmentReportQuery(), default);

        result.Rows.Select(r => r.DepartmentName).Should().Equal("Alpha", "Mike", "Zeta");
    }
}
