using System.Net;
using System.Net.Http.Json;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P0.6: the happy-path assign→return round-trip through real HTTP.
/// Boots the API in-process via <see cref="AssetFlowApiFactory"/>, seeds a
/// category + asset + employee directly via the DbContext (skips the
/// CreateAssetHandler to avoid the duplicate-tag race), then exercises
/// the controller endpoints end-to-end.
///
/// P0.0.7 (GroupBy rewrite) is still pending, so the dashboard test is
/// out of scope here. This file is intentionally narrow: one round-trip.
/// </summary>
public class AssetsControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public AssetsControllerIntegrationTests(AssetFlowApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Assign_then_Return_should_round_trip_through_http()
    {
        // Arrange — seed via the DbContext. The factory's service provider
        // exposes the same AssetFlowDbContext the controllers use.
        Guid assetId, employeeId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

            var category = Category.Create("API Test Cat", "for tests");
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            var asset = Asset.Create(
                AssetTag.Create("AST-77001"),
                "API Round-Trip Laptop",
                vendorId: null,
                categoryId: category.Id);
            db.Assets.Add(asset);

            var employee = Employee.Create(
                "Alice",
                "Anderson",
                "alice@example.com",
                EmployeeNumber.Create("EMP-77001"));
            db.Employees.Add(employee);
            await db.SaveChangesAsync();

            assetId = asset.Id;
            employeeId = employee.Id;
        }

        var client = _factory.CreateClient();

        // Act 1: assign
        var assignResponse = await client.PostAsJsonAsync(
            $"/api/assets/{assetId}/assign",
            new { employeeId, assignedByUserId = "integration-test" });

        assignResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var assignBody = await assignResponse.Content.ReadFromJsonAsync<AssignResponse>();
        assignBody!.AssignmentId.Should().NotBeEmpty();

        // The asset should now be Assigned in the database.
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var asset = await db.Assets.SingleAsync(a => a.Id == assetId);
            asset.Status.Should().Be(AssetStatus.Assigned);
            asset.AssignedToEmployeeId.Should().Be(employeeId);

            var assignment = await db.AssetAssignments.SingleAsync(a => a.Id == assignBody.AssignmentId);
            assignment.IsActive.Should().BeTrue();
            assignment.EmployeeId.Should().Be(employeeId);
        }

        // Act 2: return
        var returnResponse = await client.PostAsJsonAsync(
            $"/api/assets/{assetId}/return",
            new { returnedByUserId = "integration-test" });

        returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // The asset should be back to Available; the assignment closed.
        await using (var scope2 = _factory.Services.CreateAsyncScope())
        {
            var db = scope2.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var asset = await db.Assets.SingleAsync(a => a.Id == assetId);
            asset.Status.Should().Be(AssetStatus.Available);
            asset.AssignedToEmployeeId.Should().BeNull();

            var assignment = await db.AssetAssignments.SingleAsync(a => a.Id == assignBody.AssignmentId);
            assignment.IsActive.Should().BeFalse();
            assignment.ReturnedAt.Should().NotBeNull();
            assignment.ReturnedByUserId.Should().Be("integration-test");
        }
    }

    [Fact]
    public async Task List_assets_with_no_data_should_return_empty_paged_result()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/assets?pageNumber=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedAssets>();
        body.Should().NotBeNull();
        body!.TotalCount.Should().Be(0);
        body.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_by_id_with_unknown_id_should_return_404()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/assets/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_with_duplicate_tag_should_return_409()
    {
        // Seed one asset
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            var category = Category.Create("Dup Cat", "for tests");
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            db.Assets.Add(Asset.Create(AssetTag.Create("AST-77002"), "First", null, category.Id));
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assets", new
        {
            dto = new
            {
                tag = "AST-77002",
                name = "Second",
                categoryId = Guid.NewGuid(),
                vendorId = (Guid?)null,
                serialNumber = (string?)null,
                model = (string?)null,
                purchaseDate = (DateTimeOffset?)null,
                warrantyExpiresAt = (DateTimeOffset?)null,
                notes = (string?)null
            },
            createdByUserId = "integration-test"
        });

        // P0.4: duplicate tag is 409 Conflict via DuplicateAssetTagException
        // → DomainException → ExceptionMiddleware. This is the test that
        // proves the wiring end-to-end.
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // --- Wire-format envelopes (match the AssetsController shapes) ---

    private record AssignResponse(Guid AssignmentId);
    private record PagedAssets(IReadOnlyList<object> Items, int TotalCount, int PageNumber, int PageSize);
}
