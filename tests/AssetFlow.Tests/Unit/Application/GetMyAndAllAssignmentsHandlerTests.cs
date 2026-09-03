using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// P3.4 / C7 tests for the two new assignments endpoints:
///   - <see cref="GetMyAssignmentsHandler"/> — caller's own active assignments.
///   - <see cref="GetAllActiveAssignmentsHandler"/> — every active assignment.
/// </summary>
public class GetMyAndAllAssignmentsHandlerTests
{
    // ---------- GetMyAssignmentsHandler ----------

    [Fact]
    public async Task GetMy_WhenCallerLinkedToEmployee_ShouldReturnTheirActiveAssignments()
    {
        var uow = new FakeUnitOfWork();
        var userContext = new FakeUserContext { Roles = new[] { UserRole.Employee } };

        var me = new EmployeeBuilder().WithEmployeeNumber("EMP-70001").Build();
        var other = new EmployeeBuilder().WithEmployeeNumber("EMP-70002").Build();
        await uow.Employees.AddAsync(me);
        await uow.Employees.AddAsync(other);
        userContext.UserId = "employee-user-1";
        uow.Employees.UserIdToEmployeeId["employee-user-1"] = me.Id;

        // Own assignments (active + closed) -> only active counts.
        var myActive = new AssetAssignmentBuilder().ForEmployee(me.Id).Build();
        var myClosed = new AssetAssignmentBuilder().ForEmployee(me.Id).BuildClosed();
        // Other employee's assignment -> must NOT appear.
        var otherActive = new AssetAssignmentBuilder().ForEmployee(other.Id).Build();

        await uow.AssetAssignments.AddAsync(myActive);
        await uow.AssetAssignments.AddAsync(myClosed);
        await uow.AssetAssignments.AddAsync(otherActive);

        var result = await new GetMyAssignmentsHandler(uow, userContext)
            .Handle(new GetMyAssignmentsQuery(), default);

        result.Should().HaveCount(1);
        result[0].Id.Should().Be(myActive.Id);
        result[0].EmployeeId.Should().Be(me.Id);
        result[0].IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetMy_WhenCallerNotLinkedToEmployee_ShouldReturnEmpty()
    {
        var uow = new FakeUnitOfWork();
        var userContext = new FakeUserContext { Roles = new[] { UserRole.Employee } };
        userContext.UserId = "orphan-user"; // no UserIdToEmployeeId mapping

        // Seed some unrelated data so we can prove the handler returns
        // empty rather than skipping due to a clean store.
        await uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().Build());

        var result = await new GetMyAssignmentsHandler(uow, userContext)
            .Handle(new GetMyAssignmentsQuery(), default);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMy_WhenCallerHasNoActiveAssignments_ShouldReturnEmpty()
    {
        var uow = new FakeUnitOfWork();
        var userContext = new FakeUserContext { Roles = new[] { UserRole.Employee } };

        var me = new EmployeeBuilder().WithEmployeeNumber("EMP-70010").Build();
        await uow.Employees.AddAsync(me);
        userContext.UserId = "employee-user-1";
        uow.Employees.UserIdToEmployeeId["employee-user-1"] = me.Id;

        // Only closed assignments.
        await uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().ForEmployee(me.Id).BuildClosed());

        var result = await new GetMyAssignmentsHandler(uow, userContext)
            .Handle(new GetMyAssignmentsQuery(), default);

        result.Should().BeEmpty();
    }

    // ---------- GetAllActiveAssignmentsHandler ----------

    [Fact]
    public async Task GetAllActive_ShouldReturnEveryActiveAssignment()
    {
        var uow = new FakeUnitOfWork();

        var employeeA = new EmployeeBuilder().WithEmployeeNumber("EMP-70020").Build();
        var employeeB = new EmployeeBuilder().WithEmployeeNumber("EMP-70021").Build();
        await uow.Employees.AddAsync(employeeA);
        await uow.Employees.AddAsync(employeeB);

        var a1 = new AssetAssignmentBuilder().ForEmployee(employeeA.Id).Build();
        var a2 = new AssetAssignmentBuilder().ForEmployee(employeeB.Id).Build();
        var a3 = new AssetAssignmentBuilder().ForEmployee(employeeA.Id).Build();
        // Closed -> must NOT appear.
        var closed = new AssetAssignmentBuilder().ForEmployee(employeeA.Id).BuildClosed();
        await uow.AssetAssignments.AddAsync(a1);
        await uow.AssetAssignments.AddAsync(a2);
        await uow.AssetAssignments.AddAsync(a3);
        await uow.AssetAssignments.AddAsync(closed);

        var result = await new GetAllActiveAssignmentsHandler(uow)
            .Handle(new GetAllActiveAssignmentsQuery(), default);

        result.Should().HaveCount(3);
        result.Select(r => r.Id).Should().BeEquivalentTo(new[] { a1.Id, a2.Id, a3.Id });
        result.Should().OnlyContain(r => r.IsActive);
    }

    [Fact]
    public async Task GetAllActive_WhenNoAssignments_ShouldReturnEmpty()
    {
        var uow = new FakeUnitOfWork();

        var result = await new GetAllActiveAssignmentsHandler(uow)
            .Handle(new GetAllActiveAssignmentsQuery(), default);

        result.Should().BeEmpty();
    }
}
