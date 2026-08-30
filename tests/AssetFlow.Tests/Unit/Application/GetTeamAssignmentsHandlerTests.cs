using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="GetTeamAssignmentsHandler"/>. P2.5.
/// </summary>
public class GetTeamAssignmentsHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeUserContext _userContext = new();

    private IRequestHandler<GetTeamAssignmentsQuery, IReadOnlyList<AssetAssignmentDto>> CreateHandler() =>
        new GetTeamAssignmentsHandler(_uow, _userContext);

    [Fact]
    public async Task Handle_WhenCallerIsNotAdmin_ShouldThrowUnauthorizedAccessException()
    {
        // P2.5: only Admin can run this query until P1.1 wires user-employee
        // linking. A Manager calling this for someone else's team would
        // otherwise see data they shouldn't.
        _userContext.Roles = new[] { UserRole.Manager };

        var query = new GetTeamAssignmentsQuery(Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(query, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Admin role*");

        _uow.Employees.All.Should().BeEmpty("the handler must reject before touching the repo");
    }

    [Fact]
    public async Task Handle_WhenManagerHasNoDirectReports_ShouldReturnEmpty()
    {
        _userContext.Roles = new[] { UserRole.Admin };

        var query = new GetTeamAssignmentsQuery(Guid.NewGuid());

        var result = await CreateHandler().Handle(query, default);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenManagerHasReportsWithActiveAssignments_ShouldReturnAllActiveAssignments()
    {
        _userContext.Roles = new[] { UserRole.Admin };

        // Arrange: a manager with three direct reports, two of whom hold
        // an active assignment each. The third has nothing checked out.
        var manager = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00001")
            .WithFirstName("Mona")
            .Build();

        var reportA = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00002")
            .WithManager(manager.Id)
            .Build();
        var reportB = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00003")
            .WithManager(manager.Id)
            .Build();
        var reportC = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00004")
            .WithManager(manager.Id)
            .Build();
        var nonReport = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00005")
            .Build(); // no ManagerId — should NOT be in the team

        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(reportA);
        await _uow.Employees.AddAsync(reportB);
        await _uow.Employees.AddAsync(reportC);
        await _uow.Employees.AddAsync(nonReport);

        var assetA = Guid.NewGuid();
        var assetB = Guid.NewGuid();

        var activeA = new AssetAssignmentBuilder()
            .ForAsset(assetA)
            .ForEmployee(reportA.Id)
            .Build();
        var activeB = new AssetAssignmentBuilder()
            .ForAsset(assetB)
            .ForEmployee(reportB.Id)
            .Build();
        var closedC = new AssetAssignmentBuilder()
            .ForEmployee(reportC.Id)
            .BuildClosed(); // returned — should NOT be in the result
        var nonReportAssignment = new AssetAssignmentBuilder()
            .ForEmployee(nonReport.Id)
            .Build(); // not a team member — should NOT be in the result

        await _uow.AssetAssignments.AddAsync(activeA);
        await _uow.AssetAssignments.AddAsync(activeB);
        await _uow.AssetAssignments.AddAsync(closedC);
        await _uow.AssetAssignments.AddAsync(nonReportAssignment);

        // Act
        var result = await CreateHandler().Handle(new GetTeamAssignmentsQuery(manager.Id), default);

        // Assert
        result.Should().HaveCount(2);
        result.Select(r => r.Id).Should().BeEquivalentTo(new[] { activeA.Id, activeB.Id });
        result.Select(r => r.EmployeeId).Should().BeEquivalentTo(new[] { reportA.Id, reportB.Id });
        result.Should().OnlyContain(r => r.IsActive);
    }

    [Fact]
    public async Task Handle_WhenManagerHasNoActiveAssignmentsInTeam_ShouldReturnEmpty()
    {
        _userContext.Roles = new[] { UserRole.Admin };

        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00010").Build();
        var report = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00011")
            .WithManager(manager.Id)
            .Build();

        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(report);

        // The report once had an assignment but it's already returned.
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForEmployee(report.Id).BuildClosed());

        var result = await CreateHandler().Handle(new GetTeamAssignmentsQuery(manager.Id), default);

        result.Should().BeEmpty();
    }
}
