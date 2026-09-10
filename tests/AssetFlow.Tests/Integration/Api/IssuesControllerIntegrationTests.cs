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
/// P3 close-out: end-to-end coverage for <c>IssuesController</c>.
///
/// Scope (the minimum that closes the gap; the UI consumer drives future
/// additions such as <c>GET /api/issues/{id}</c>):
///   - <c>POST /api/issues</c> — file a new issue. Any authenticated user.
///   - <c>GET /api/issues</c> — paged list, optional <c>status</c> /
///     <c>assetId</c> filters. Any authenticated user.
///   - <c>POST /api/issues/{id}/status</c> — lifecycle transition.
///     Manager or above.
///
/// The handler enforces the state machine (Open -> InProgress -> Resolved
/// -> Closed) and the 409 path is covered by the existing
/// <c>UpdateIssueStatusHandler</c> handler tests, not the controller
/// integration tests — we keep the controller test focused on the wire.
/// </summary>
public class IssuesControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public IssuesControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    // ---------- POST /api/issues ----------

    [Fact]
    public async Task Create_WithValidPayload_AsEmployee_ShouldReturn201()
    {
        // Arrange: category + asset + a known employee (so the FK check passes).
        Guid assetId, employeeId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var category = Category.Create("Issues Create Cat", "for /issues tests");
            db.Categories.Add(category);
            var employee = Employee.Create(
                "Issue", "Filer", "issue-filer@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-86001"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            var asset = Asset.Create(
                AssetTag.Create("AST-86001"),
                "Issue Test Laptop",
                vendorId: null,
                categoryId: category.Id);
            db.Assets.Add(asset);
            await db.SaveChangesAsync();

            assetId = asset.Id;
            employeeId = employee.Id;
        }

        // Act
        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Employee, employeeId: employeeId);
        // Priority is the IssuePriority enum (Low=0, Medium=1, High=2, Critical=3).
        // The wire format is integer because no JsonStringEnumConverter is
        // registered globally — adding one would change the contract for
        // every other DTO. Single-property opt-in is overkill for one DTO.
        var resp = await client.PostAsJsonAsync("/api/issues", new
        {
            assetId,
            reportedByEmployeeId = employeeId,
            title = "Laptop won't boot",
            description = "Pressing the power button does nothing; no LED activity.",
            priority = 2 // High
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        // Controller returns the new issue id as the JSON body. Read the
        // raw Guid instead of a wrapped envelope — matches the wire format
        // of the other create endpoints (Assets, Maintenance).
        var body = await resp.Content.ReadFromJsonAsync<Guid>();
        body.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Create_WithUnknownAsset_ShouldReturn404()
    {
        // Arrange: employee so ReportedByEmployeeId passes the FK check,
        // but the asset id is bogus so the handler throws KeyNotFoundException.
        Guid employeeId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var employee = Employee.Create(
                "Issue", "Orphan", "issue-orphan@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-86002"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            employeeId = employee.Id;
        }

        var client = await TestAuthHelper.CreateClientAsAsync(
            _factory, UserRole.Employee, employeeId: employeeId);
        var resp = await client.PostAsJsonAsync("/api/issues", new
        {
            assetId = Guid.NewGuid(),
            reportedByEmployeeId = employeeId,
            title = "Phantom issue",
            description = "Filed against a non-existent asset; should 404.",
            priority = 0 // Low
        });

        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/issues", new
        {
            assetId = Guid.NewGuid(),
            reportedByEmployeeId = Guid.NewGuid(),
            title = "Anon",
            description = "Should be blocked by [Authorize].",
            priority = 0 // Low
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---------- POST /api/issues/{id}/status ----------

    [Fact]
    public async Task UpdateStatus_AsManager_OpenToInProgress_ShouldReturn200()
    {
        // Arrange: seed an Open issue.
        Guid issueId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var category = Category.Create("Issues Status Cat", "for /issues tests");
            db.Categories.Add(category);
            var employee = Employee.Create(
                "Issue", "Status", "issue-status@assetflow-tests.example.com",
                EmployeeNumber.Create("EMP-86003"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            var asset = Asset.Create(
                AssetTag.Create("AST-86002"),
                "Status Test Laptop",
                vendorId: null,
                categoryId: category.Id);
            db.Assets.Add(asset);
            await db.SaveChangesAsync();

            db.AssetIssues.Add(AssetIssue.Create(
                asset.Id,
                employee.Id,
                "Test",
                "Test description.",
                IssuePriority.Medium,
                new FakeDateTimeProvider()));
            await db.SaveChangesAsync();

            issueId = db.AssetIssues.Local.First().Id;
        }

        // Act — login as Manager, transition to InProgress.
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Manager);
        var resp = await client.PostAsJsonAsync(
            $"/api/issues/{issueId}/status",
            new { issueId, newStatus = "InProgress", resolutionNotes = (string?)null });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateStatus_AsEmployee_ShouldReturn403()
    {
        // The lifecycle endpoint is Manager-or-above. An Employee token
        // must be rejected by the policy before the handler runs.
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
        var resp = await client.PostAsJsonAsync(
            $"/api/issues/{Guid.NewGuid()}/status",
            new { issueId = Guid.NewGuid(), newStatus = "InProgress", resolutionNotes = (string?)null });

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ---------- GET /api/issues ----------

    [Fact]
    public async Task List_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/issues");
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_AsEmployee_ShouldReturn200WithPagedResult()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
        var resp = await client.GetAsync("/api/issues?pageNumber=1&pageSize=10");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<PagedIssues>();
        body.Should().NotBeNull();
        body!.PageNumber.Should().Be(1);
        body.PageSize.Should().Be(10);
        // The list is shared across the class fixture (xUnit IClassFixture
        // persists), so don't assert a specific count — only the shape.
        body.TotalCount.Should().BeGreaterThanOrEqualTo(0);
    }

    // --- Wire-format envelopes (match the IssuesController shapes) ---

    private record PagedIssues(IReadOnlyList<object> Items, int TotalCount, int PageNumber, int PageSize);
}