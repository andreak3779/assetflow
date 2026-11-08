using AssetFlow.Application;
using AssetFlow.Infrastructure;
using AssetFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// <see cref="WebApplicationFactory{TEntryPoint}"/> for the AssetFlow API.
/// Boots <c>Program.cs</c> in-process and points the DbContext at the
/// integration test database (Cosmos emulator when available, SQLite
/// fallback otherwise — see <see cref="Persistence.CosmosDbContextFixture"/>).
///
/// P0 ships without auth, so no JWT minting is required. P1 will override
/// the auth scheme here to inject a test principal.
/// </summary>
public class AssetFlowApiFactory : WebApplicationFactory<Program>
{
    public string DatabaseName { get; } = $"AssetFlow-ApiTests-{Guid.NewGuid():N}";
    public string? SqlitePath { get; } = Path.Combine(
        Path.GetTempPath(),
        $"assetflow-api-tests-{Guid.NewGuid():N}.db");

    public bool IsCosmosReachable { get; } = ProbeCosmos();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Set the environment to "Testing" so Program.cs can skip the
        // HTTPS redirect (the factory host is HTTP only).
        builder.UseEnvironment("Testing");
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // No-op for the connection string here — the actual provider
            // swap happens in ConfigureServices below. The committed
            // appsettings.json connection string is fine for the Cosmos
            // case; we don't need to inject a different one in either
            // branch because the SQLite branch doesn't read it.
        });

        builder.ConfigureServices(services =>
        {
            if (!IsCosmosReachable)
            {
                // SQLite fallback: strip the Cosmos DbContext registration
                // and the EF Core infrastructure services (provider-extension
                // helpers), then re-register with SQLite. The filter catches
                // every descriptor under Microsoft.EntityFrameworkCore.*
                // (Cosmos registers helpers across multiple sub-namespaces
                // — SqliteRelationshipDetector, CosmosQuerySqlGenerator, etc.)
                // plus the DbContext types and our own Infrastructure types.
                var toRemove = services
                    .Where(d => IsCosmosLeftover(d))
                    .ToList();
                foreach (var d in toRemove) services.Remove(d);

                services.AddSqliteTestInfrastructure($"Data Source={SqlitePath}");

                // The CosmosBootstrapper is provider-aware and calls
                // EnsureCreatedAsync for non-Cosmos providers, so we
                // keep it. It synthesises the schema the API host's
                // DbContext needs on first request.
            }
            // When the emulator IS reachable, leave the Cosmos
            // registration alone — AddInfrastructureServices already
            // wired it up against the committed emulator key.

            // Strip the seed hosted services UNCONDITIONALLY — in both
            // provider branches. The controller integration tests seed
            // their own data per-test (or assert an empty list), and a
            // background seed would interfere. The seed's own tests
            // exercise it directly via BuildHost in
            // SeedDataHostedServiceTests.
            //
            // This used to live inside the `if (!IsCosmosReachable)`
            // branch, which meant the Cosmos branch kept the seeds and
            // the two provider paths behaved differently — a silent
            // difference between local and CI runs.
            if (StripSeedServices)
            {
                var seedDescriptors = services
                    .Where(d => d.ImplementationType == typeof(SeedDataHostedService)
                             || d.ImplementationType == typeof(SeedUsersHostedService))
                    .ToList();
                foreach (var d in seedDescriptors) services.Remove(d);
            }
        });
    }

    /// <summary>
    /// Whether the seed hosted services are removed from the test host.
    ///
    /// <para>
    /// Default <c>true</c>: the controller tests bootstrap their own
    /// users through <see cref="TestAuthHelper"/> with per-test emails,
    /// so the seeded users would otherwise linger in the shared Identity
    /// store and make role-membership assertions (e.g. "exactly one
    /// Admin") ambiguous.
    /// </para>
    ///
    /// <para>
    /// Override to <c>false</c> to test the seeded state itself — see
    /// <see cref="SeededApiFactory"/>, which proves the documented
    /// credentials work through the real HTTP login endpoint.
    /// </para>
    /// </summary>
    protected virtual bool StripSeedServices => true;

    private static bool IsCosmosLeftover(ServiceDescriptor d)
    {
        var name = d.ServiceType.FullName ?? d.ServiceType.Name;
        var impl = d.ImplementationType?.FullName ?? d.ImplementationType?.Name;

        // Catch every EF Core internal service. Cosmos registers
        // SqliteRelationshipDetector etc. with non-Cosmos names but
        // they all live under Microsoft.EntityFrameworkCore.* and get
        // re-registered when we call AddSqliteTestInfrastructure
        // (which uses AddDbContext → UseSqlite → AddEntityFrameworkSqlite).
        if (name.StartsWith("Microsoft.EntityFrameworkCore.", StringComparison.Ordinal))
            return true;

        // Our own Infrastructure types (DbContext, repositories) — add
        // them back fresh. The CosmosBootstrapper is provider-aware and
        // is intentionally kept; it calls EnsureCreated for SQLite.
        if (name == typeof(AssetFlowDbContext).FullName) return true;
        if (name == typeof(DbContextOptions<AssetFlowDbContext>).FullName) return true;
        if (name == typeof(DbContextOptions).FullName) return true;
        if (name == "AssetFlow.Application.Abstractions.IUnitOfWork") return true;
        if (impl?.StartsWith("AssetFlow.Infrastructure.Repositories.", StringComparison.Ordinal) == true) return true;

        // NOTE: the seed hosted services (SeedDataHostedService,
        // SeedUsersHostedService) are stripped separately and
        // unconditionally in ConfigureWebHost — see StripSeedServices.
        // They must not be handled here, because this method only runs
        // in the SQLite branch.

        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && SqlitePath is not null)
        {
            try { if (File.Exists(SqlitePath)) File.Delete(SqlitePath); }
            catch { /* ignore */ }
        }
        base.Dispose(disposing);
    }

    private static bool ProbeCosmos()
    {
        try
        {
            using var client = new System.Net.Sockets.TcpClient();
            return client.ConnectAsync("localhost", 8081)
                         .Wait(TimeSpan.FromMilliseconds(500))
                   && client.Connected;
        }
        catch
        {
            return false;
        }
    }
}
