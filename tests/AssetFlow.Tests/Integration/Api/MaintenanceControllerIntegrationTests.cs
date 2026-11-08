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
/// End-to-end coverage for <c>MaintenanceController</c>'s completion
/// endpoint (<c>POST /api/maintenance/{id}/complete</c>).
///
/// The endpoint is the only way an asset leaves
/// <c>UnderMaintenance</c> and returns to <c>Available</c>, so the tests
/// cover the happy path (asset is released), the body/route id mismatch
/// guard (400), the Admin-only policy (403), the missing-record path
/// (404), and the state-machine guard (409 when the record is already
/// completed).
/// </summary>
public class MaintenanceControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public MaintenanceControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    // ---------- POST /api/maintenance/{id}/complete ----------

    [Fact]
    public async Task Complete_AsAdmin_ShouldReturn200AndReturnAssetToAvailable()
    {
        // Arrange
        var assetId = await SeedAvailableAssetAsync("AST-88001");
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var recordId = await CreateMaintenanceAsync(client, assetId);

        // Act
        var resp = await client.PostAsJsonAsync($"/api/maintenance/{recordId}/complete", new
        {
            maintenanceRecordId = recordId,
            resolutionNotes = "Replaced the failed battery pack.",
            // Optional fields: omitted date defaults to "today" via the
            // injected clock; cost is captured when supplied.
            completedDate = (DateOnly?)null,
            cost = (decimal?)125.50m
        });

        // Assert — 200 with the completed record's id.
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var returnedId = await resp.Content.ReadJsonAsync<Guid>();
        returnedId.Should().Be(recordId);

        // The asset must be back in inventory.
        var assetResp = await client.GetAsync($"/api/assets/{assetId}");
        assetResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var raw = await assetResp.Content.ReadAsStringAsync();
        raw.Should().Contain("\"status\":\"Available\"");

        var asset = await assetResp.Content.ReadJsonAsync<AssetDetailDto>();
        asset!.Status.Should().Be(AssetStatus.Available);
    }

    [Fact]
    public async Task Complete_WithMismatchedBodyId_ShouldReturn400()
    {
        // Arrange
        var assetId = await SeedAvailableAssetAsync("AST-88002");
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var recordId = await CreateMaintenanceAsync(client, assetId);

        // Act — body carries a different maintenance record id.
        var resp = await client.PostAsJsonAsync($"/api/maintenance/{recordId}/complete", new
        {
            maintenanceRecordId = Guid.NewGuid(),
            resolutionNotes = "Body id does not match the route.",
            completedDate = (DateOnly?)null,
            cost = (decimal?)null
        });

        // Assert — same convention as PUT /api/maintenance/{id}.
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var raw = await resp.Content.ReadAsStringAsync();
        raw.Should().Contain("MaintenanceRecordId in body does not match route id.");
    }

    [Fact]
    public async Task Complete_AsEmployee_ShouldReturn403()
    {
        // Arrange — the record is created by an Admin; the Employee only
        // attempts the completion.
        var assetId = await SeedAvailableAssetAsync("AST-88003");
        var adminClient = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var recordId = await CreateMaintenanceAsync(adminClient, assetId);

        var employeeClient = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);

        // Act
        var resp = await employeeClient.PostAsJsonAsync($"/api/maintenance/{recordId}/complete", new
        {
            maintenanceRecordId = recordId,
            resolutionNotes = "Employees must not complete maintenance.",
            completedDate = (DateOnly?)null,
            cost = (decimal?)null
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Complete_WithUnknownRecord_ShouldReturn404()
    {
        // Arrange
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var unknownId = Guid.NewGuid();

        // Act — body and route ids agree, but no such record exists.
        var resp = await client.PostAsJsonAsync($"/api/maintenance/{unknownId}/complete", new
        {
            maintenanceRecordId = unknownId,
            resolutionNotes = "No such maintenance record.",
            completedDate = (DateOnly?)null,
            cost = (decimal?)null
        });

        // Assert
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Complete_AlreadyCompletedRecord_ShouldReturn409()
    {
        // Arrange
        var assetId = await SeedAvailableAssetAsync("AST-88004");
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var recordId = await CreateMaintenanceAsync(client, assetId);

        var body = new
        {
            maintenanceRecordId = recordId,
            resolutionNotes = "First completion.",
            completedDate = (DateOnly?)null,
            cost = (decimal?)null
        };

        var first = await client.PostAsJsonAsync($"/api/maintenance/{recordId}/complete", body);
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act — complete the same record a second time.
        var second = await client.PostAsJsonAsync($"/api/maintenance/{recordId}/complete", body);

        // Assert — InvalidStatusTransitionException maps to 409 Conflict.
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // ---------- helpers ----------

    /// <summary>
    /// Seeds an <c>Available</c> asset (plus its category) directly via the
    /// DbContext so the maintenance-create endpoint can move it into
    /// <c>UnderMaintenance</c>.
    /// </summary>
    private async Task<Guid> SeedAvailableAssetAsync(string tag)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        var category = Category.Create($"Maintenance Cat {tag}", "for /api/maintenance tests");
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var asset = Asset.Create(
            AssetTag.Create(tag),
            $"Maintenance Test Asset {tag}",
            vendorId: null,
            categoryId: category.Id);
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        return asset.Id;
    }

    /// <summary>
    /// Schedules maintenance through the real <c>POST /api/maintenance</c>
    /// endpoint so the record and the asset's <c>UnderMaintenance</c>
    /// transition are both produced by production code.
    /// </summary>
    private static async Task<Guid> CreateMaintenanceAsync(HttpClient client, Guid assetId)
    {
        var resp = await client.PostAsJsonAsync("/api/maintenance", new
        {
            assetId,
            title = "Scheduled battery replacement",
            description = "Battery no longer holds a charge.",
            type = "Repair",
            // ScheduledDate must not be in the past (validator rule).
            scheduledDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            cost = (decimal?)null,
            vendorId = (Guid?)null,
            notes = (string?)null
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await resp.Content.ReadJsonAsync<Guid>();
        id.Should().NotBeEmpty();
        return id;
    }
}
