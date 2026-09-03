using System.Net;
using System.Net.Http.Json;
using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P3.4 / C7: end-to-end coverage for <c>DashboardController</c>'s
/// <c>GET /summary</c> endpoint. The role-scoping logic is unit-tested
/// in <c>GetDashboardSummaryHandlerScopeTests</c>; these tests prove
/// the controller wiring, auth pipeline, and JSON envelope are sound.
/// </summary>
public class DashboardControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public DashboardControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetSummary_AsAdmin_ShouldReturn200WithScopeAll()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        body.Should().NotBeNull();
        body!.Scope.Should().Be("all");
        body.TotalAssets.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task GetSummary_AsAuditor_ShouldReturn200WithScopeAll()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Auditor);
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        body.Should().NotBeNull();
        body!.Scope.Should().Be("all");
    }

    [Fact]
    public async Task GetSummary_AsManager_NotLinkedToEmployee_ShouldReturn200WithScopeUnknown()
    {
        // Manager role but no EmployeeId linkage -> scope = "unknown".
        // Counts are zero (the handler does not call GetCountByStatusAsync
        // for the unknown path).
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Manager);
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        body.Should().NotBeNull();
        body!.Scope.Should().Be("unknown");
        body.TotalAssets.Should().Be(0);
    }

    [Fact]
    public async Task GetSummary_AsEmployee_NotLinkedToEmployee_ShouldReturn200WithScopeUnknown()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        body.Should().NotBeNull();
        body!.Scope.Should().Be("unknown");
        body.TotalAssets.Should().Be(0);
    }

    [Fact]
    public async Task GetSummary_AsEmployee_LinkedToEmployee_ShouldReturn200WithScopeSelf()
    {
        // Arrange: create a real Employee row and link the test user to it.
        Guid employeeId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var employee = Employee.Create(
                "Dash",
                "SelfTester",
                "dash-selftester@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-82001"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            employeeId = employee.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Employee, employeeId: employeeId);
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        body.Should().NotBeNull();
        body!.Scope.Should().Be("self");
    }

    [Fact]
    public async Task GetSummary_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/dashboard/summary");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
