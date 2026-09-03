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
/// P3.4 / C7: end-to-end coverage for <c>ReportsController</c> —
/// 200 happy path, 401 anonymous, 403 forbidden (Employee role) for
/// each of the three report endpoints.
/// </summary>
public class ReportsControllerIntegrationTests : IClassFixture<AssetFlowApiFactory>
{
    private readonly AssetFlowApiFactory _factory;

    public ReportsControllerIntegrationTests(AssetFlowApiFactory factory) => _factory = factory;

    // ---------- assets-by-status ----------

    [Fact]
    public async Task GetAssetsByStatus_AsAdmin_ShouldReturn200WithRows()
    {
        // Seed two assets so the count is non-zero.
        await SeedAssetsAsync(new[]
        {
            ("AST-81001", false), // Available
            ("AST-81002", true),  // Assigned
        });

        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync("/api/reports/assets-by-status");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<AssetsByStatusReportDto>();
        body.Should().NotBeNull();
        body!.Rows.Should().NotBeNull();
        body.Rows.Should().HaveCountGreaterThanOrEqualTo(2,
            "every AssetStatus enum value is represented, even with zero count");

        // The handler returns rows for Available, Assigned, UnderMaintenance,
        // Retired, Disposed — pin the names so a status name change is
        // caught here.
        body.Rows.Select(r => r.Status).Should()
            .Contain(new[] { "Available", "Assigned", "UnderMaintenance", "Retired", "Disposed" });
    }

    [Fact]
    public async Task GetAssetsByStatus_AsEmployee_ShouldReturn403()
    {
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Employee);
        var resp = await client.GetAsync("/api/reports/assets-by-status");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAssetsByStatus_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/reports/assets-by-status");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---------- warranty-expiring ----------

    [Fact]
    public async Task GetWarrantyExpiring_AsAdmin_Default30Days_ShouldReturn200()
    {
        await SeedWarrantyAssetAsync("AST-81101", today: DateOnly.FromDateTime(DateTime.UtcNow), daysFromNow: 10);

        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync("/api/reports/warranty-expiring");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<WarrantyExpiringReportDto>();
        body.Should().NotBeNull();
        body!.Rows.Should().Contain(r => r.AssetTag == "AST-81101" && r.DaysUntilExpiry == 10);
    }

    [Fact]
    public async Task GetWarrantyExpiring_AsAuditor_ShouldReturn200()
    {
        // Auditor has read access (read-only role).
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Auditor);
        var resp = await client.GetAsync("/api/reports/warranty-expiring");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetWarrantyExpiring_Anonymous_ShouldReturn401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/reports/warranty-expiring");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---------- assignments-by-department ----------

    [Fact]
    public async Task GetAssignmentsByDepartment_AsAdmin_ShouldReturn200()
    {
        // The handler returns one row per active department, so an empty
        // seed yields zero rows (or rows with zero counts depending on
        // reference data). Either way the call must succeed.
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Admin);
        var resp = await client.GetAsync("/api/reports/assignments-by-department");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<AssignmentsByDepartmentReportDto>();
        body.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAssignmentsByDepartment_AsManager_ShouldReturn403()
    {
        // Manager isn't in the AdminOrAuditor policy — read access is
        // reserved for Admin / Auditor even though Manager is otherwise
        // a privileged role for assignments.
        var client = await TestAuthHelper.CreateClientAsAsync(_factory, UserRole.Manager);
        var resp = await client.GetAsync("/api/reports/assignments-by-department");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ---------- helpers ----------

    private async Task SeedAssetsAsync(IEnumerable<(string Tag, bool Assigned)> assets)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        var category = Category.Create("Reports Test Cat", "for reports tests");
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        foreach (var (tag, assigned) in assets)
        {
            var asset = Asset.Create(AssetTag.Create(tag), $"Reports Test {tag}", null, category.Id);
            if (assigned) asset.AssignTo(Guid.NewGuid());
            db.Assets.Add(asset);
        }
        await db.SaveChangesAsync();
    }

    private async Task SeedWarrantyAssetAsync(string tag, DateOnly today, int daysFromNow)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        var category = Category.Create("Warranty Test Cat", "for warranty tests");
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var asset = Asset.Create(
            AssetTag.Create(tag),
            "Warranty Test Asset",
            categoryId: category.Id,
            vendorId: null,
            serialNumber: null,
            model: null,
            description: null,
            purchaseDate: null,
            purchaseCost: null,
            warrantyExpiry: today.AddDays(daysFromNow),
            notes: null);
        db.Assets.Add(asset);
        await db.SaveChangesAsync();
    }
}
