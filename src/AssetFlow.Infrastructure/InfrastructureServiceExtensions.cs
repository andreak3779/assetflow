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

    /// <summary>
    /// Production path: register the DbContext against the Azure Cosmos
    /// DB Emulator (or a real Cosmos account — same provider, same
    /// connection-string shape).
    /// </summary>
    public static IServiceCollection AddCosmosInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string databaseName = DefaultDatabaseName)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException("Database name is required.", nameof(databaseName));

        // No MigrationsAssembly() call: Cosmos has no relational migrations.
        // Schema provisioning happens via CosmosBootstrapper at app start.
        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseCosmos(connectionString, databaseName));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddAssetFlowIdentity();
        return services;
    }

    /// <summary>
    /// Test path: register the DbContext against an in-memory SQLite file.
    /// Used by <c>AssetFlowApiFactory</c> when the Cosmos emulator isn't
    /// reachable. The Cosmos provider-extension services and DbContext
    /// registration from <c>AddCosmosInfrastructure</c> must be removed
    /// first (the factory does this); otherwise EF throws on first
    /// DbContext resolution ("Only a single database provider can be
    /// registered").
    /// </summary>
    public static IServiceCollection AddSqliteTestInfrastructure(
        this IServiceCollection services,
        string sqliteConnectionString)
    {
        if (string.IsNullOrWhiteSpace(sqliteConnectionString))
            throw new ArgumentException("Connection string is required.", nameof(sqliteConnectionString));

        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseSqlite(sqliteConnectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddAssetFlowIdentity();
        return services;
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
        string databaseName = DefaultDatabaseName)
        => services.AddCosmosInfrastructure(connectionString, databaseName);
}