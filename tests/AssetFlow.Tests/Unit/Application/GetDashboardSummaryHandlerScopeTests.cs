using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// P3.2 role-scoping tests for <see cref="GetDashboardSummaryHandler"/>.
///
/// Scope rules:
///   - Admin / Auditor -> "all" (org-wide precomputed counts).
///   - Manager with linked employee -> "team" (self + direct reports).
///   - Employee with linked employee -> "self" (own footprint only).
///   - Authenticated but no resolvable Employee link -> "unknown" (zeros).
///
/// These tests build their own fresh fakes per fact so the assertion is
/// exact — they don't share data with the unscoped-path tests in
/// <c>GetDashboardAndIssuesHandlerTests</c>.
/// </summary>
public class GetDashboardSummaryHandlerScopeTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeUserContext _userContext = new();

    private GetDashboardSummaryHandler CreateHandler() => new(_uow, _userContext);

    [Fact]
    public async Task Handle_AsAdmin_ShouldReturnScopeAll()
    {
        // Default FakeUserContext is already Admin. Confirm.
        _userContext.Roles.Should().Contain(UserRole.Admin);

        // Seed some data so we can also verify counts come back non-zero.
        var employee = new EmployeeBuilder().Build();
        await _uow.Employees.AddAsync(employee);
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(asset.Id).ForEmployee(employee.Id).Build());
        await _uow.AssetIssues.AddAsync(new AssetIssueBuilder().WithReporter(employee.Id).Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("all");
        result.ActiveAssignments.Should().BeGreaterThan(0);
        result.ActiveIssues.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Handle_AsAuditor_ShouldReturnScopeAll()
    {
        _userContext.UserId = "auditor-1";
        _userContext.Roles = new[] { UserRole.Auditor };

        // Seed data so we can confirm the unscoped precomputed path runs.
        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-10001").Build());
        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-10002").Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("all");
        result.TotalAssets.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task Handle_AsManager_WithDirectReports_ShouldReturnScopeTeam()
    {
        // Manager user with a linked Employee row.
        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00001").Build();
        await _uow.Employees.AddAsync(manager);
        var report1 = new EmployeeBuilder().WithEmployeeNumber("EMP-00002").WithManager(manager.Id).Build();
        var report2 = new EmployeeBuilder().WithEmployeeNumber("EMP-00003").WithManager(manager.Id).Build();
        await _uow.Employees.AddAsync(report1);
        await _uow.Employees.AddAsync(report2);
        // Unrelated employee that should be excluded.
        await _uow.Employees.AddAsync(new EmployeeBuilder().WithEmployeeNumber("EMP-00004").Build());

        _userContext.UserId = "manager-user-1";
        _userContext.Roles = new[] { UserRole.Manager };
        _uow.Employees.UserIdToEmployeeId["manager-user-1"] = manager.Id;

        // Seed an assignment only for report1 -> should count.
        var asset1 = new AssetBuilder().WithTag("AST-20001").BuildAssigned();
        await _uow.Assets.AddAsync(asset1);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(asset1.Id).ForEmployee(report1.Id).Build());

        // Seed an assignment only for the unrelated employee -> must NOT count.
        var asset2 = new AssetBuilder().WithTag("AST-20002").BuildAssigned();
        await _uow.Assets.AddAsync(asset2);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(asset2.Id).ForEmployee(Guid.NewGuid()).Build());

        // Issue reported by report2 -> should count.
        await _uow.AssetIssues.AddAsync(
            new AssetIssueBuilder().WithReporter(report2.Id).Build());

        // Issue reported by the unrelated employee -> must NOT count.
        await _uow.AssetIssues.AddAsync(
            new AssetIssueBuilder().WithReporter(Guid.NewGuid()).Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("team");
        result.ActiveAssignments.Should().Be(1);  // only report1's assignment
        result.ActiveIssues.Should().Be(1);        // only report2's issue
        result.AssignedAssets.Should().Be(1);      // only the asset assigned to report1
    }

    [Fact]
    public async Task Handle_AsEmployee_WithLinkedUser_ShouldReturnScopeSelf()
    {
        var me = new EmployeeBuilder().WithEmployeeNumber("EMP-00010").Build();
        await _uow.Employees.AddAsync(me);
        await _uow.Employees.AddAsync(new EmployeeBuilder().WithEmployeeNumber("EMP-00011").Build());

        _userContext.UserId = "employee-user-1";
        _userContext.Roles = new[] { UserRole.Employee };
        _uow.Employees.UserIdToEmployeeId["employee-user-1"] = me.Id;

        // Own asset + assignment -> count.
        var ownAsset = new AssetBuilder().WithTag("AST-30001").BuildAssigned();
        await _uow.Assets.AddAsync(ownAsset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(ownAsset.Id).ForEmployee(me.Id).Build());

        // Someone else's assignment -> must NOT count.
        var otherAsset = new AssetBuilder().WithTag("AST-30002").BuildAssigned();
        await _uow.Assets.AddAsync(otherAsset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(otherAsset.Id).ForEmployee(Guid.NewGuid()).Build());

        // Own reported issue -> count.
        await _uow.AssetIssues.AddAsync(
            new AssetIssueBuilder().WithReporter(me.Id).Build());

        // Someone else's issue -> must NOT count.
        await _uow.AssetIssues.AddAsync(
            new AssetIssueBuilder().WithReporter(Guid.NewGuid()).Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("self");
        result.ActiveAssignments.Should().Be(1);
        result.ActiveIssues.Should().Be(1);
        result.AssignedAssets.Should().Be(1);
    }

    /// <summary>
    /// Regression test for the double-count bug: the scoped path used to
    /// report the same "distinct assets held" number for TotalAssets,
    /// AvailableAssets AND AssignedAssets — so an employee holding one
    /// laptop saw "1 total / 1 available / 1 assigned", claiming one
    /// asset was simultaneously available and assigned.
    ///
    /// The scoped path now reports a per-status breakdown, so an assigned
    /// asset counts as Assigned only.
    /// </summary>
    [Fact]
    public async Task Handle_AsEmployee_ShouldNotReportAssignedAssetAsAvailable()
    {
        var me = new EmployeeBuilder().WithEmployeeNumber("EMP-00021").Build();
        await _uow.Employees.AddAsync(me);

        _userContext.UserId = "employee-user-2";
        _userContext.Roles = new[] { UserRole.Employee };
        _uow.Employees.UserIdToEmployeeId["employee-user-2"] = me.Id;

        // One asset, currently assigned to me.
        var asset = new AssetBuilder().WithTag("AST-60001").BuildAssigned();
        await _uow.Assets.AddAsync(asset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(asset.Id).ForEmployee(me.Id).Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("self");
        result.TotalAssets.Should().Be(1);
        result.AssignedAssets.Should().Be(1);

        // The bug: the asset was reported as available too. An assigned
        // asset is not available — Asset.AssignTo() flips the status.
        result.AvailableAssets.Should().Be(0);
        result.UnderMaintenanceAssets.Should().Be(0);

        // The four asset cards must partition the scoped assets, not
        // double-count them.
        (result.AvailableAssets + result.AssignedAssets + result.UnderMaintenanceAssets)
            .Should().Be(result.TotalAssets);
    }

    /// <summary>
    /// The team scope reports each held asset under its own status, and
    /// only the team's assets — not the org's.
    /// </summary>
    [Fact]
    public async Task Handle_AsManager_ShouldReportTeamAssetsUnderTheirOwnStatus()
    {
        var manager = new EmployeeBuilder().WithEmployeeNumber("EMP-00031").Build();
        await _uow.Employees.AddAsync(manager);
        var report = new EmployeeBuilder().WithEmployeeNumber("EMP-00032").WithManager(manager.Id).Build();
        await _uow.Employees.AddAsync(report);

        _userContext.UserId = "manager-user-2";
        _userContext.Roles = new[] { UserRole.Manager };
        _uow.Employees.UserIdToEmployeeId["manager-user-2"] = manager.Id;

        // One asset assigned to the report.
        var teamAsset = new AssetBuilder().WithTag("AST-70001").BuildAssigned();
        await _uow.Assets.AddAsync(teamAsset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(teamAsset.Id).ForEmployee(report.Id).Build());

        // One asset assigned to someone outside the team — must not count.
        var outsider = new EmployeeBuilder().WithEmployeeNumber("EMP-00033").Build();
        await _uow.Employees.AddAsync(outsider);
        var otherAsset = new AssetBuilder().WithTag("AST-70002").BuildAssigned();
        await _uow.Assets.AddAsync(otherAsset);
        await _uow.AssetAssignments.AddAsync(
            new AssetAssignmentBuilder().ForAsset(otherAsset.Id).ForEmployee(outsider.Id).Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("team");
        result.TotalAssets.Should().Be(1);
        result.AssignedAssets.Should().Be(1);
        result.AvailableAssets.Should().Be(0);
        result.UnderMaintenanceAssets.Should().Be(0);
    }

    [Fact]
    public async Task Handle_AsAuthenticatedButUnlinked_ShouldReturnScopeUnknownWithZeros()
    {
        // Authenticated user that has no UserIdToEmployeeId mapping.
        _userContext.UserId = "orphan-user";
        _userContext.Roles = new[] { UserRole.Employee };

        // Seed unrelated data so we can prove the handler actually returns
        // zeros (and not just "no data happened to exist").
        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-40001").Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().Build());
        await _uow.AssetIssues.AddAsync(new AssetIssueBuilder().Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("unknown");
        result.TotalAssets.Should().Be(0);
        result.AvailableAssets.Should().Be(0);
        result.AssignedAssets.Should().Be(0);
        result.UnderMaintenanceAssets.Should().Be(0);
        result.ActiveIssues.Should().Be(0);
        result.ActiveAssignments.Should().Be(0);
    }

    [Fact]
    public async Task Handle_AsManagerWithoutLinkedEmployee_ShouldReturnScopeUnknownWithZeros()
    {
        // Manager role but no resolvable Employee row. Should still be
        // treated as "unknown" rather than crashing or leaking org-wide data.
        _userContext.UserId = "manager-no-link";
        _userContext.Roles = new[] { UserRole.Manager };

        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-50001").Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("unknown");
        result.ActiveAssignments.Should().Be(0);
        result.ActiveIssues.Should().Be(0);
    }

    [Fact]
    public async Task Handle_AsAnonymous_ShouldReturnScopeUnknownWithZeros()
    {
        // [Authorize] should normally keep anonymous callers out, but if
        // one ever reaches the handler we treat them as unlinked so we
        // don't leak org-wide counts through the dashboard payload.
        _userContext.UserId = null;
        _userContext.Roles = Array.Empty<UserRole>();

        // Seed some unrelated data so we can prove the handler returns
        // zeros rather than leaking counts.
        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-60001").Build());
        await _uow.AssetAssignments.AddAsync(new AssetAssignmentBuilder().Build());
        await _uow.AssetIssues.AddAsync(new AssetIssueBuilder().Build());

        var result = await CreateHandler().Handle(new GetDashboardSummaryQuery(), default);

        result.Scope.Should().Be("unknown");
        result.TotalAssets.Should().Be(0);
        result.ActiveAssignments.Should().Be(0);
        result.ActiveIssues.Should().Be(0);
    }
}
