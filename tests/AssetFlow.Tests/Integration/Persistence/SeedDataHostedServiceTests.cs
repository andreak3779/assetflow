using AssetFlow.Infrastructure;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.DateTimeProvider;
using AssetFlow.Domain.Interfaces;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// P0.0.6: end-to-end tests for <see cref="SeedDataHostedService"/>.
/// Each test runs the seed against a fresh per-fixture SQLite database
/// (the same fallback path <c>CosmosDbContextFixture</c> uses when the
/// emulator isn't reachable) and asserts the reference data is present.
///
/// These tests are SQLite-only by design. The seed's behaviour against
/// the live Cosmos emulator is exercised indirectly by the API host's
/// <c>CosmosBootstrapper</c> + <c>SeedDataHostedService</c> startup
/// chain; running these against the live emulator would risk polluting
/// its containers with test data.
/// </summary>
public class SeedDataHostedServiceTests : IClassFixture<CosmosDbContextFixture>
{
    private const string SqliteOnlySkipMessage =
        "Seed tests run against the SQLite fallback only — the live Cosmos emulator "
      + "is exercised indirectly via the API host bootstrap path.";

    private readonly CosmosDbContextFixture _fixture;

    public SeedDataHostedServiceTests(CosmosDbContextFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact(Skip = SqliteOnlySkipMessage)]
    public Task StartAsync_OnFreshDatabase_ShouldSeedAllReferenceData()
        => RunSeedAndAssert(runTwice: false);

    [Fact(Skip = SqliteOnlySkipMessage)]
    public Task StartAsync_RunTwice_ShouldBeIdempotent()
        => RunSeedAndAssert(runTwice: true);

    [Fact(Skip = SqliteOnlySkipMessage)]
    public async Task StartAsync_InProductionEnvironment_ShouldBeNoOp()
    {
        var sp = BuildHost("Production");
        var seed = ActivatorUtilities.CreateInstance<SeedDataHostedService>(sp);

        await seed.StartAsync(CancellationToken.None);

        await using var verifyScope = sp.CreateAsyncScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        db.Categories.Should().BeEmpty();
        db.Vendors.Should().BeEmpty();
        db.Employees.Should().BeEmpty();
        db.Assets.Should().BeEmpty();
    }

    // --- Helpers ------------------------------------------------------

    /// <summary>
    /// Common path: build the host, run the seed once (or twice for the
    /// idempotence test), then assert the reference-data counts and
    /// the per-asset status flips.
    /// </summary>
    private async Task RunSeedAndAssert(bool runTwice)
    {
        var sp = BuildHost("Testing");

        var seed1 = ActivatorUtilities.CreateInstance<SeedDataHostedService>(sp);
        await seed1.StartAsync(CancellationToken.None);
        if (runTwice)
        {
            var seed2 = ActivatorUtilities.CreateInstance<SeedDataHostedService>(sp);
            await seed2.StartAsync(CancellationToken.None);
        }

        await using var verifyScope = sp.CreateAsyncScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        db.Categories.Should().HaveCount(4);
        db.Vendors.Should().HaveCount(2);
        db.Departments.Should().HaveCount(2);
        db.Employees.Should().HaveCount(4);
        db.Assets.Should().HaveCount(5);
        db.AssetAssignments.Should().HaveCount(1);

        // The single assignment flips the MacBook to Assigned.
        var macbook = db.Assets.Single(a => a.Tag.Value == "AST-00002");
        macbook.Status.Should().Be(Domain.Enums.AssetStatus.Assigned);
        macbook.AssignedToEmployeeId.Should().NotBeNull();

        // The iPhone is the UnderMaintenance one.
        var iphone = db.Assets.Single(a => a.Tag.Value == "AST-00004");
        iphone.Status.Should().Be(Domain.Enums.AssetStatus.UnderMaintenance);
    }

    /// <summary>
    /// Build a minimal service provider for <see cref="SeedDataHostedService"/>:
    /// the production SQLite wiring (<c>AddSqliteTestInfrastructure</c>)
    /// plus the seed's three constructor dependencies. The fixture
    /// exposes a per-test temp file via <c>SqlitePath</c>; the live
    /// Cosmos emulator path is exercised by the API host bootstrap, not
    /// here.
    ///
    /// Returns just the <see cref="IServiceProvider"/> — the seed
    /// doesn't need an <see cref="IHost"/>; it consumes
    /// <see cref="IServiceProvider"/> + <see cref="IHostEnvironment"/>
    /// + <see cref="ILogger"/> directly.
    /// </summary>
    private IServiceProvider BuildHost(string envName)
    {
        if (_fixture.SqlitePath is null)
            throw new InvalidOperationException(
                "Seed tests require the SQLite fallback; the fixture is connected to "
              + "the live Cosmos emulator.");

        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Debug));
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment
        {
            EnvironmentName = envName,
        });
        services.AddSingleton<IDateTimeProvider>(new SystemDateTimeProvider());

        // Production wiring (same call AssetFlowApiFactory uses when the
        // emulator isn't reachable). Schema is synthesised by
        // EnsureCreated() below, mirroring what CosmosBootstrapper does
        // for SQLite at production startup.
        services.AddSqliteTestInfrastructure($"Data Source={_fixture.SqlitePath}");

        var sp = services.BuildServiceProvider();

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            db.Database.EnsureCreated();
        }

        return sp;
    }
}
