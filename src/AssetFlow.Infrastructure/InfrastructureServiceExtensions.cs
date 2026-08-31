using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.DateTimeProvider;
using AssetFlow.Infrastructure.Identity;
using AssetFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Infrastructure;

/// <summary>
/// DI registration for the Infrastructure layer:
/// the EF Core DbContext (Cosmos-backed in production, SQLite-backed in
/// the integration test fallback) and the concrete UnitOfWork implementation.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public const string DefaultDatabaseName = "AssetFlow";
    public const string DefaultIdentityConnectionString = "Data Source=./assetflow-identity.db";

    /// <summary>
    /// Production path: register the domain DbContext against the Azure
    /// Cosmos DB Emulator (or a real Cosmos account — same provider,
    /// same connection-string shape) and the Identity DbContext against
    /// SQLite (P1.1 split).
    /// </summary>
    public static IServiceCollection AddCosmosInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string databaseName = DefaultDatabaseName,
        string? identityConnectionString = null)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException("Database name is required.", nameof(databaseName));

        // No MigrationsAssembly() call: Cosmos has no relational migrations.
        // Schema provisioning happens via CosmosBootstrapper at app start.
        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseCosmos(connectionString, databaseName));
        AddIdentityContext(services, identityConnectionString ?? DefaultIdentityConnectionString);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddAssetFlowIdentity();
        return services;
    }

    /// <summary>
    /// Test path: register the domain DbContext against an in-memory
    /// SQLite file and the Identity DbContext against a separate
    /// SQLite file. Used by <c>AssetFlowApiFactory</c> when the Cosmos
    /// emulator isn't reachable.
    /// </summary>
    public static IServiceCollection AddSqliteTestInfrastructure(
        this IServiceCollection services,
        string sqliteConnectionString,
        string? identitySqliteConnectionString = null)
    {
        if (string.IsNullOrWhiteSpace(sqliteConnectionString))
            throw new ArgumentException("Connection string is required.", nameof(sqliteConnectionString));

        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseSqlite(sqliteConnectionString));
        AddIdentityContext(
            services,
            identitySqliteConnectionString
                ?? $"Data Source={Path.Combine(Path.GetTempPath(), $"assetflow-identity-tests-{Guid.NewGuid():N}.db")}");

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddAssetFlowIdentity();
        return services;
    }

    /// <summary>
    /// Registers <see cref="AssetFlowIdentityDbContext"/> against a
    /// SQLite connection string. Identity tables always live on SQLite
    /// (P1.1) — Cosmos can't model the schema. A separate file from
    /// the test-fallback domain DB keeps the two stores from
    /// interfering with each other.
    /// </summary>
    private static void AddIdentityContext(IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AssetFlowIdentityDbContext>(options =>
            options.UseSqlite(connectionString));
    }

    /// <summary>
    /// Backwards-compatible shim — equivalent to
    /// <see cref="AddCosmosInfrastructure"/>. The project name in the
    /// status doc still says "AddInfrastructureServices" everywhere;
    /// keeping the alias avoids a sweep.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        string connectionString,
        string databaseName = DefaultDatabaseName,
        string? identityConnectionString = null)
        => services.AddCosmosInfrastructure(connectionString, databaseName, identityConnectionString);
}