using System.Net.Sockets;

namespace AssetFlow.Tests.Integration.Persistence;

/// <summary>
/// A <see cref="FactAttribute"/> that skips itself when the live Cosmos
/// DB Emulator is reachable.
///
/// <para>
/// Rationale: the seed tests write reference data into whichever
/// database the fixture is pointed at. Running them against the live
/// emulator would pollute its containers with test data, so they must
/// run against the SQLite fallback only.
/// </para>
///
/// <para>
/// The existing seed tests hard-skip unconditionally with a
/// <c>[Fact(Skip = ...)]</c> attribute, which means they never execute —
/// even in the environments where the SQLite fallback is the only
/// option. This attribute keeps the same "SQLite only" rule but lets the
/// tests actually run (and therefore actually verify the seed) whenever
/// the emulator isn't available.
/// </para>
/// </summary>
public sealed class SqliteOnlyFactAttribute : FactAttribute
{
    private const int ProbeTimeoutMilliseconds = 500;

    public SqliteOnlyFactAttribute()
    {
        if (IsCosmosEmulatorReachable())
        {
            Skip = "Seed tests run against the SQLite fallback only — the live Cosmos "
                + "emulator is exercised indirectly via the API host bootstrap path.";
        }
    }

    /// <summary>
    /// True when the Cosmos DB Emulator's gateway (port 8081) accepts a
    /// TCP connection. Mirrors the probe in
    /// <see cref="CosmosDbContextFixture"/> so both agree on which
    /// backend is active.
    /// </summary>
    internal static bool IsCosmosEmulatorReachable()
    {
        try
        {
            using var client = new TcpClient();
            var task = client.ConnectAsync("localhost", 8081);
            return task.Wait(ProbeTimeoutMilliseconds) && client.Connected;
        }
        catch
        {
            return false;
        }
    }
}
