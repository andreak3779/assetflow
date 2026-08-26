using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// End-to-end smoke tests against the local database (Cosmos emulator
/// when available, SQLite fallback otherwise — see <see cref="CosmosDbContextFixture"/>).
///
/// The Identity round-trip test (P0.0.2) is intentionally out of scope here:
/// the Identity-vs-domain DbContext split (P1.1) is still pending, so
/// <c>ctx.Users</c> round-trips through the Cosmos provider which doesn't
/// support Identity. The Identity test is skipped; the domain round-trip
/// test is live.
/// </summary>
public class AssetFlowDbContextTests : IClassFixture<CosmosDbContextFixture>
{
    private const string IdentitySkippedMessage =
        "Awaiting P1.1 (Identity-vs-domain DbContext split) — see docs/AssetFlow_STATUS.md.";

    private readonly CosmosDbContextFixture _fixture;

    public AssetFlowDbContextTests(CosmosDbContextFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Asset_ShouldRoundTripThroughDbContext()
    {
        // The Cosmos provider maps ValueObjects via OwnsOne and the entity
        // ends up serialised as a sub-document. On read, EF rehydrates it
        // through the same configuration. This test exercises that path.
        await using var ctx = _fixture.CreateContext();

        // FK requires a real Category (Cosmos has no referential integrity,
        // but the entity still demands a non-empty Guid at the C# level).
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

        // Detached retrieval in a fresh context confirms the row
        // persisted, not just sat in the change tracker.
        await using var ctx2 = _fixture.CreateContext();
        var loaded = await ctx2.Assets.FirstAsync(a => a.Id == asset.Id);

        loaded.Name.Should().Be("Integration Laptop");
        loaded.Tag.Value.Should().Be("AST-99999");
        loaded.Status.Should().Be(AssetStatus.Available);
    }

    [Fact(Skip = IdentitySkippedMessage)]
    public async Task ApplicationUser_CanBeCreatedAndRetrieved()
    {
        // P1.1: once the domain DbContext is Cosmos-only and the Identity
        // DbContext is SQLite-only, this test will move to a SQLite
        // IdentityDbContextFixture and use the standard UserStore.
        await using var ctx = _fixture.CreateContext();
        await Task.CompletedTask; // body never runs; test is skipped.
    }
}
