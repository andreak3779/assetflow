using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// P3.7 / Issue 3: end-to-end coverage for <see cref="SeedUsersHostedService"/>.
///
/// Before this service existed there was no way to sign in to a local
/// instance — no seeded credentials for <c>POST /api/auth/login</c>, and
/// no <c>ApplicationUser</c> → <c>Employee</c> link, so every
/// role-scoped endpoint (dashboard, my-assignments) resolved scope
/// "unknown".
///
/// These tests run against the SQLite fallback only (the live emulator
/// path is exercised indirectly via the API host's bootstrap chain —
/// running them against the emulator would pollute its containers with
/// test data). Same pattern as <c>SeedDataHostedServiceTests</c>.
/// </summary>
public class SeedUsersHostedServiceTests : IClassFixture<CosmosDbContextFixture>
{
    private readonly CosmosDbContextFixture _fixture;

    public SeedUsersHostedServiceTests(CosmosDbContextFixture fixture)
    {
        _fixture = fixture;
    }

    [SqliteOnlyFact]
    public async Task StartAsync_OnFreshDatabase_ShouldCreateOneUserPerRole()
    {
        var sp = BuildHost("Testing");
        await RunSeedChainAsync(sp, CancellationToken.None);

        await using var scope = sp.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        (await users.GetUsersInRoleAsync(UserRoleNames.Admin)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Manager)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Employee)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Auditor)).Should().ContainSingle();
    }

    [SqliteOnlyFact]
    public async Task StartAsync_ShouldLinkEachUserToItsEmployee()
    {
        // The link is what makes the role-scoped endpoints work: without
        // it the dashboard reports scope "unknown" and "my assignments"
        // always returns an empty list.
        var sp = BuildHost("Testing");
        await RunSeedChainAsync(sp, CancellationToken.None);

        await using var scope = sp.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        var alice = await users.FindByEmailAsync("alice.anderson@assetflow.example.com");
        alice.Should().NotBeNull();
        alice!.EmployeeId.Should().NotBeNull("the seeded user must link to a domain Employee row");

        // The link must point at a real Employee — an FK to a missing row
        // would silently produce scope "unknown" at runtime.
        var employee = await db.Employees
            .FirstOrDefaultAsync(e => e.Id == alice.EmployeeId.Value);
        employee.Should().NotBeNull();
        employee!.EmployeeNumber.Value.Should().Be("EMP-00001");
    }

    [SqliteOnlyFact]
    public async Task StartAsync_RunTwice_ShouldBeIdempotent()
    {
        var sp = BuildHost("Testing");

        await RunSeedChainAsync(sp, CancellationToken.None);

        var seed2 = ActivatorUtilities.CreateInstance<SeedUsersHostedService>(sp);
        await seed2.StartAsync(CancellationToken.None);

        await using var scope = sp.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Four users total — no duplicates from the second pass.
        (await users.GetUsersInRoleAsync(UserRoleNames.Admin)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Manager)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Employee)).Should().ContainSingle();
        (await users.GetUsersInRoleAsync(UserRoleNames.Auditor)).Should().ContainSingle();
    }

    [SqliteOnlyFact]
    public async Task StartAsync_InProductionEnvironment_ShouldBeNoOp()
    {
        var sp = BuildHost("Production");
        var seed = ActivatorUtilities.CreateInstance<SeedUsersHostedService>(sp);

        await seed.StartAsync(CancellationToken.None);

        await using var scope = sp.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        (await users.GetUsersInRoleAsync(UserRoleNames.Admin)).Should().BeEmpty();
        (await users.GetUsersInRoleAsync(UserRoleNames.Manager)).Should().BeEmpty();
    }

    [SqliteOnlyFact]
    public async Task SeededUser_ShouldBeAbleToAuthenticate()
    {
        // The whole point of the seed: a credential that actually works
        // against POST /api/auth/login.
        var sp = BuildHost("Testing");
        await RunSeedChainAsync(sp, CancellationToken.None);

        await using var scope = sp.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var alice = await users.FindByEmailAsync("alice.anderson@assetflow.example.com");
        alice.Should().NotBeNull();

        var valid = await users.CheckPasswordAsync(alice!, SeedUsersHostedService.DefaultSeedPassword);
        valid.Should().BeTrue("the documented seed password must authenticate");
    }

    // --- Helpers ------------------------------------------------------

    /// <summary>
    /// Runs the seed chain exactly as <c>Program.cs</c> registers it:
    /// the domain seed first (it creates the Employee rows), then the
    /// user seed (it links users to those Employee rows).
    ///
    /// The ordering is a real dependency, not a convenience — the user
    /// seed resolves each user's Employee by employee number, so it has
    /// to run after the domain seed has written those rows.
    /// </summary>
    private static async Task RunSeedChainAsync(IServiceProvider sp, CancellationToken ct)
    {
        var domainSeed = ActivatorUtilities.CreateInstance<SeedDataHostedService>(sp);
        await domainSeed.StartAsync(ct);

        var userSeed = ActivatorUtilities.CreateInstance<SeedUsersHostedService>(sp);
        await userSeed.StartAsync(ct);
    }

    /// <summary>
    /// Builds a service provider with the production Identity wiring
    /// (SQLite) plus the two dependencies the seed needs.
    ///
    /// Returns the <see cref="IServiceProvider"/> — the seed consumes
    /// <c>IServiceProvider</c> + <c>IHostEnvironment</c> + <c>ILogger</c>
    /// directly.
    /// </summary>
    private IServiceProvider BuildHost(string envName)
    {
        if (_fixture.SqlitePath is null)
            throw new InvalidOperationException(
                "User-seed tests require the SQLite fallback; the fixture is connected to "
              + "the live Cosmos emulator.");

        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Debug));
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment
        {
            EnvironmentName = envName,
        });

        // AddSqliteTestInfrastructure wires AssetFlowDbContext (SQLite),
        // AssetFlowIdentityDbContext (a separate SQLite file),
        // AddAssetFlowIdentity (UserManager + RoleManager) and the
        // repositories — exactly what the runtime uses.
        services.AddSqliteTestInfrastructure($"Data Source={_fixture.SqlitePath}");

        var sp = services.BuildServiceProvider();

        // Synthesise the schema for both contexts, mirroring what
        // CosmosBootstrapper does at runtime.
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
            db.Database.EnsureCreated();

            var identityDb = scope.ServiceProvider.GetRequiredService<AssetFlowIdentityDbContext>();
            identityDb.Database.EnsureCreated();
        }

        return sp;
    }
}
