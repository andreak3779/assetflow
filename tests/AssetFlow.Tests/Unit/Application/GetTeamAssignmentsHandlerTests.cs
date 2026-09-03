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
/// TDD specs for <see cref="GetTeamAssignmentsHandler"/>. P2.5 — the
/// handler was previously Admin-only; Pass C5 loosens that to
/// "Manager-of-own-team OR Admin / Auditor". These tests pin down the
/// new authorization rules.
/// </summary>
public class GetTeamAssignmentsHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeUserContext _userContext = new();

    private IRequestHandler<GetTeamAssignmentsQuery, IReadOnlyList<AssetAssignmentDto>> CreateHandler() =>
        new GetTeamAssignmentsHandler(_uow, _userContext);

    // ---------- Authorization ----------

    [Fact]
    public async Task Handle_WhenCallerIsEmployee_ShouldThrowUnauthorizedAccessException()
    {
        // Employee role isn't allowed — they should fetch their own
        // assignments via GET /my (C7), not the team endpoint.
        _userContext.Roles = new[] { UserRole.Employee };

        var query = new GetTeamAssignmentsQuery(Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(query, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Manager, Admin, or Auditor*");

        _uow.Employees.All.Should().BeEmpty("the handler must reject before touching the repo");
    }

    [Fact]
    public async Task Handle_WhenCallerIsManager_QueryingOwnTeam_ShouldReturnAssignments()
    {
        // Arrange: manager + 2 reports + assignments.
        var manager = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00001")
            .Build();
        var reportA = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00002")
            .WithManager(manager.Id)
            .Build();
        var reportB = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00003")
            .WithManager(manager.Id)
            .Build();

        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(reportA);
        await _uow.Employees.AddAsync(reportB);

        var activeA = new AssetAssignmentBuilder().ForEmployee(reportA.Id).Build();
        var activeB = new AssetAssignmentBuilder().ForEmployee(reportB.Id).Build();
        await _uow.AssetAssignments.AddAsync(activeA);
        await _uow.AssetAssignments.AddAsync(activeB);

        // Wire the caller's user id to the manager's Employee row.
        _userContext.UserId = "manager-user-1";
        _userContext.Roles = new[] { UserRole.Manager };
        _uow.Employees.UserIdToEmployeeId["manager-user-1"] = manager.Id;

        // Act
        var result = await CreateHandler().Handle(new GetTeamAssignmentsQuery(manager.Id), default);

        // Assert
        result.Should().HaveCount(2);
        result.Select(r => r.Id).Should().BeEquivalentTo(new[] { activeA.Id, activeB.Id });
    }

    [Fact]
    public async Task Handle_WhenCallerIsManager_QueryingDifferentTeam_ShouldThrowUnauthorizedAccessException()
    {
        // The Manager's linked Employee.Id is "manager.Id", but the
        // request asks for another manager's team — must reject.
        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00020").Build();
        var otherManager = new EmployeeBuilder().WithEmployeeNumber("EMP-00021").Build();
        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(otherManager);

        _userContext.UserId = "manager-user-1";
        _userContext.Roles = new[] { UserRole.Manager };
        _uow.Employees.UserIdToEmployeeId["manager-user-1"] = manager.Id;

        var query = new GetTeamAssignmentsQuery(otherManager.Id);

        var act = async () => await CreateHandler().Handle(query, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*own team*");
    }

    [Fact]
    public async Task Handle_WhenCallerIsManager_WithoutLinkedEmployee_ShouldThrowUnauthorizedAccessException()
    {
        // Manager role but no UserId -> EmployeeId link. Should still
        // 403 rather than leak org-wide assignments.
        _userContext.UserId = "manager-no-link";
        _userContext.Roles = new[] { UserRole.Manager };

        var query = new GetTeamAssignmentsQuery(Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(query, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*own team*");
    }

    [Fact]
    public async Task Handle_WhenCallerIsAdmin_QueryingAnyTeam_ShouldReturnAssignments()
    {
        // Admin path bypasses the manager-of-own-team check.
        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00030").Build();
        var report = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00031")
            .WithManager(manager.Id)
            .Build();
        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(report);

        var active = new AssetAssignmentBuilder().ForEmployee(report.Id).Build();
        await _uow.AssetAssignments.AddAsync(active);

        _userContext.Roles = new[] { UserRole.Admin }; // default user id OK

        var result = await CreateHandler().Handle(new GetTeamAssignmentsQuery(manager.Id), default);

        result.Should().HaveCount(1);
        result[0].Id.Should().Be(active.Id);
    }

    [Fact]
    public async Task Handle_WhenCallerIsAuditor_QueryingAnyTeam_ShouldReturnAssignments()
    {
        // Auditor path also bypasses the manager-of-own-team check —
        // read-only access is sufficient for the team endpoint.
        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00040").Build();
        var report = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00041")
            .WithManager(manager.Id)
            .Build();
        await _uow.Employees.AddAsync(manager);
        await _uow.Employees.AddAsync(report);

        var active = new AssetAssignmentBuilder().ForEmployee(report.Id).Build();
        await _uow.AssetAssignments.AddAsync(active);

        _userContext.Roles = new[] { UserRole.Auditor };

        var result = await CreateHandler().Handle(new GetTeamAssignmentsQuery(manager.Id), default);

        result.Should().HaveCount(1);
        result[0].Id.Should().Be(active.Id);
    }

    // ---------- Data shape (unchanged from before Pass C5) ----------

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
            .WithEmployeeNumber("EMP-00100")
            .WithFirstName("Mona")
            .Build();

        var reportA = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00101")
            .WithManager(manager.Id)
            .Build();
        var reportB = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00102")
            .WithManager(manager.Id)
            .Build();
        var reportC = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00103")
            .WithManager(manager.Id)
            .Build();
        var nonReport = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00104")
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

        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00110").Build();
        var report = new EmployeeBuilder()
            .WithEmployeeNumber("EMP-00111")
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
