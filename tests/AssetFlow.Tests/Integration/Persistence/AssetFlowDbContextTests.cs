using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// End-to-end smoke tests against the local database.
/// Verifies that the EF Core model snapshot matches a working schema and
/// that entities round-trip through the DbContext.
/// </summary>
///
/// <remarks>
/// P0.0.2: The domain DbContext pivoted from SQLite to Azure Cosmos DB (emulator).
/// These tests are skipped pending the new <c>CosmosDbContextFixture</c> (P0.0.8)
/// and the Identity-vs-domain DbContext split (P1.1).
/// </remarks>
public class AssetFlowDbContextTests : IClassFixture<DbContextFixture>
{
    private const string SkippedMessage =
        "Awaiting P0.0.8 (CosmosDbContextFixture) — see docs/AssetFlow_STATUS.md.";

    private readonly DbContextFixture _fixture;

    public AssetFlowDbContextTests(DbContextFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact(Skip = SkippedMessage)]
    public async Task Database_ShouldHaveAllDomainTables()
    {
        await using var ctx = _fixture.CreateContext();

        var tableNames = new[]
        {
            "Assets", "AssetAssignments", "AssetIssues",
            "Categories", "Departments", "Employees",
            "MaintenanceRecords", "Vendors",
            "AspNetUsers", "AspNetRoles"
        };

        foreach (var table in tableNames)
        {
            var exists = await ctx.Database
                .SqlQueryRaw<int>(
                    "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = {0}",
                    table)
                .FirstAsync();
            exists.Should().Be(1, $"table '{table}' should exist");
        }
    }

    [Fact(Skip = SkippedMessage)]
    public async Task Asset_ShouldRoundTripThroughDbContext()
    {
        await using var ctx = _fixture.CreateContext();

        // FK requires a real Category.
        var category = Category.Create("Integration Test Category", "for tests");
        ctx.Categories.Add(category);
        await ctx.SaveChangesAsync();

        var asset = Asset.Create(
            AssetTag.Create("AST-99999"),
            "Integration Laptop",
            vendorId: null,
            categoryId: category.Id);

        ctx.Assets.Add(asset);
        await ctx.SaveChangesAsync();

        // Detached retrieval in a fresh context.
        await using var ctx2 = _fixture.CreateContext();
        var loaded = await ctx2.Assets.FirstAsync(a => a.Id == asset.Id);

        loaded.Name.Should().Be("Integration Laptop");
        loaded.Tag.Value.Should().Be("AST-99999");
        loaded.Status.Should().Be(AssetStatus.Available);
    }

    [Fact(Skip = SkippedMessage)]
    public async Task ApplicationUser_CanBeCreatedAndRetrieved()
    {
        await using var ctx = _fixture.CreateContext();

        var user = new ApplicationUser
        {
            UserName = "alice@example.com",
            Email = "alice@example.com",
            EmailConfirmed = true
        };

        var hasher = new PasswordHasher<ApplicationUser>();
        user.PasswordHash = hasher.HashPassword(user, "Password!1");

        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        await using var ctx2 = _fixture.CreateContext();
        var loaded = await ctx2.Users.FirstAsync(u => u.Email == "alice@example.com");
        loaded.UserName.Should().Be("alice@example.com");
        loaded.PasswordHash.Should().NotBeNullOrEmpty();
    }
}

/// <summary>
/// Shared fixture that points the DbContext at a temp file (so the
/// dev 'assetflow.db' isn't polluted). Each test class instance gets
/// a fresh context but shares the same schema.
/// </summary>
public class DbContextFixture : IDisposable
{
    public string DbPath { get; }

    public DbContextFixture()
    {
        DbPath = Path.Combine(Path.GetTempPath(), $"assetflow-tests-{Guid.NewGuid():N}.db");
    }

    public AssetFlowDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseSqlite($"Data Source={DbPath}")
            .Options;
        var ctx = new AssetFlowDbContext(options);
        ctx.Database.Migrate(); // apply migrations to the temp db
        return ctx;
    }

    public void Dispose()
    {
        try { if (File.Exists(DbPath)) File.Delete(DbPath); } catch { /* ignore */ }
    }
}