using System.Net.Sockets;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// Fixture for end-to-end tests that exercise the real DbContext + repositories
/// against the local database. Replaces the old SQLite-temp-file
/// <c>DbContextFixture</c> for the Cosmos pivot (P0.0.8).
///
/// Strategy: prefer the Cosmos DB Emulator (the project's actual runtime);
/// fall back to a SQLite temp file when the emulator isn't reachable so the
/// suite still runs in environments without Docker (CI runners, contributor
/// laptops, sandboxed shells). Tests are marked
/// <c>[Fact(Skip = ...)]</c> if neither is available.
/// </summary>
public class CosmosDbContextFixture : IDisposable
{
    public enum Backend { Cosmos, Sqlite }

    public Backend ActiveBackend { get; }
    public string DatabaseName { get; }
    public string? SqlitePath { get; }

    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromMilliseconds(500);

    public CosmosDbContextFixture()
    {
        // Generate a unique database name per fixture so concurrent test
        // runs don't trample each other's state.
        DatabaseName = $"AssetFlow-Tests-{Guid.NewGuid():N}";

        if (IsCosmosEmulatorReachable())
        {
            ActiveBackend = Backend.Cosmos;
        }
        else
        {
            // P0.0.8: SQLite is a faithful enough stand-in for the LINQ
            // surface these tests exercise (GetById, GetPaged, GroupBy
            // fallback). It's NOT a substitute for a Cosmos run on CI,
            // but it lets the suite stay useful in environments without
            // Docker. CI gates on a real emulator run via the cosmos-up
            // script before dotnet test.
            ActiveBackend = Backend.Sqlite;
            SqlitePath = Path.Combine(
                Path.GetTempPath(),
                $"assetflow-tests-{Guid.NewGuid():N}.db");
        }
    }

    /// <summary>
    /// True when the Cosmos DB Emulator's gateway (port 8081) accepts a
    /// TCP connection. Doesn't speak the wire protocol — it only confirms
    /// the port is open. The EnsureCreated call below is the real readiness
    /// probe.
    /// </summary>
    private static bool IsCosmosEmulatorReachable()
    {
        try
        {
            using var client = new TcpClient();
            var task = client.ConnectAsync("localhost", 8081);
            return task.Wait(ProbeTimeout) && client.Connected;
        }
        catch
        {
            return false;
        }
    }

    public AssetFlowDbContext CreateContext()
    {
        var options = ActiveBackend switch
        {
            Backend.Cosmos => BuildCosmosOptions(),
            Backend.Sqlite => BuildSqliteOptions(),
            _ => throw new InvalidOperationException(
                $"Unknown backend: {ActiveBackend}")
        };

        var ctx = new AssetFlowDbContext(options);
        // Cosmos: EnsureCreatedAsync is a no-op if the database exists.
        // SQLite: same call synthesises the schema from the model — the
        // only schema-creation path now that the EF migrations were
        // deleted in the P0.0 pivot. Per-test (not per-fixture) so each
        // test gets a fresh schema when the fixture recycles.
        //
        // The Cosmos provider's sync IO check fires as an exception, not
        // a warning. We suppress the SyncNotSupported event so a sync
        // EnsureCreated() works at test fixture time. Production code
        // (CosmosBootstrapper) uses EnsureCreatedAsync — the suppression
        // is scoped to the test DbContext options, not the runtime.
        ctx.Database.EnsureCreated();
        return ctx;
    }

    private DbContextOptions<AssetFlowDbContext> BuildCosmosOptions()
    {
        // The committed appsettings.json connection string is the local
        // emulator default. Override via the same env var the API uses.
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AssetFlowDb")
            ?? "AccountEndpoint=https://localhost:8081/;AccountKey=C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==;DisableServerCertificateValidation=true";

        return new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseCosmos(connectionString, DatabaseName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CosmosEventId.SyncNotSupported))
            .Options;
    }

    private DbContextOptions<AssetFlowDbContext> BuildSqliteOptions()
    {
        return new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseSqlite($"Data Source={SqlitePath}")
            .Options;
    }

    public void Dispose()
    {
        // Best-effort cleanup. The Cosmos database lives only for the
        // lifetime of the test run (unique name), so no explicit drop is
        // needed. SQLite is a temp file we delete.
        if (SqlitePath is not null)
        {
            try { if (File.Exists(SqlitePath)) File.Delete(SqlitePath); }
            catch { /* ignore */ }
        }
    }
}
