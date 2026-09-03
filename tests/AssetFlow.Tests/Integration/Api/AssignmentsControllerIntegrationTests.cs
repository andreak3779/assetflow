using System.Net;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P3.4 / C7: end-to-end coverage for <c>AssignmentsController</c>:
///   - <c>GET /api/assignments/my</c> — own assignments.
///   - <c>GET /api/assignments/team/{managerId}</c> — manager-of-own-team auth.
///   - <c>GET /api/assignments</c> — Admin / Auditor only.
/// </summary>
public class AssignmentsControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public AssignmentsControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    // ---------- /my ----------

    [Fact]
    public async Task GetMy_AsEmployee_LinkedToEmployee_ShouldReturnOwnActiveAssignments()
    {
        // Arrange: employee + category + asset + active assignment + closed assignment.
        Guid employeeId, activeAssignmentId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var clock = new FakeDateTimeProvider();

            var category = Category.Create("Assign My Cat", "for /my tests");
            db.Categories.Add(category);
            var employee = Employee.Create(
                "Assign",
                "MyTester",
                "assign-mytester@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83001"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            var asset = Asset.Create(AssetTag.Create("AST-83001"), "/my Asset", null, category.Id);
            asset.AssignTo(employee.Id);
            db.Assets.Add(asset);
            await db.SaveChangesAsync();

            var assignment = AssetAssignment.Create(asset.Id, employee.Id, "admin-user", clock, null);
            db.AssetAssignments.Add(assignment);
            await db.SaveChangesAsync();

            employeeId = employee.Id;
            activeAssignmentId = assignment.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Employee, employeeId: employeeId);

        var resp = await client.GetAsync("/api/assignments/my");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<List<AssetAssignmentDto>>();
        body.Should().NotBeNull();
        body!.Should().ContainSingle(a => a.Id == activeAssignmentId);
    }

    [Fact]
    public async Task GetMy_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/assignments/my");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---------- /team/{managerId} ----------

    [Fact]
    public async Task GetTeam_AsManager_OwnTeam_ShouldReturn200()
    {
        // Arrange: manager employee with a direct report who has an
        // active assignment. Link the Manager test user to the manager
        // employee row.
        Guid managerId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var clock = new FakeDateTimeProvider();

            var manager = Employee.Create(
                "Team",
                "ManagerOwner",
                "team-mgr-owner@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83100"));
            var report = Employee.Create(
                "Team",
                "Report",
                "team-report@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83101"),
                departmentId: null,
                managerId: manager.Id);
            db.Employees.Add(manager);
            db.Employees.Add(report);
            await db.SaveChangesAsync();

            var category = Category.Create("Team Assign Cat", "for team tests");
            db.Categories.Add(category);
            var asset = Asset.Create(AssetTag.Create("AST-83100"), "Team Asset", null, category.Id);
            db.Assets.Add(asset);
            await db.SaveChangesAsync();

            db.AssetAssignments.Add(AssetAssignment.Create(asset.Id, report.Id, "admin-user", clock, null));
            await db.SaveChangesAsync();

            managerId = manager.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Manager, employeeId: managerId);

        var resp = await client.GetAsync($"/api/assignments/team/{managerId}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<List<AssetAssignmentDto>>();
        body.Should().NotBeNull();
        body!.Should().HaveCountGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task GetTeam_AsManager_DifferentTeam_ShouldReturn403()
    {
        // Two distinct employees; link the test Manager user to one,
        // request the other.
        Guid otherManagerId;
        Guid linkedManagerId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var manager = Employee.Create(
                "Linked",
                "Mgr",
                "linked-mgr@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83200"));
            var other = Employee.Create(
                "Other",
                "Mgr",
                "other-mgr@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83201"));
            db.Employees.Add(manager);
            db.Employees.Add(other);
            await db.SaveChangesAsync();
            linkedManagerId = manager.Id;
            otherManagerId = other.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Manager, employeeId: linkedManagerId);

        var resp = await client.GetAsync($"/api/assignments/team/{otherManagerId}");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetTeam_AsAdmin_AnyTeam_ShouldReturn200()
    {
        Guid managerId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var manager = Employee.Create(
                "Admin",
                "Mgr",
                "admin-mgr@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-83300"));
            db.Employees.Add(manager);
            await db.SaveChangesAsync();
            managerId = manager.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync($"/api/assignments/team/{managerId}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ---------- / (all active) ----------

    [Fact]
    public async Task GetAll_AsAdmin_ShouldReturn200()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync("/api/assignments");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<List<AssetAssignmentDto>>();
        body.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAll_AsEmployee_ShouldReturn403()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
        var resp = await client.GetAsync("/api/assignments");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAll_AsManager_ShouldReturn403()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Manager);
        var resp = await client.GetAsync("/api/assignments");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAll_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/assignments");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
