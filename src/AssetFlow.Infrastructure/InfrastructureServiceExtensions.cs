using AssetFlow.Application.Abstractions;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Infrastructure;

/// <summary>
/// DI registration for the Infrastructure layer:
/// the EF Core DbContext (Cosmos-backed) and the concrete UnitOfWork implementation.
/// Repositories are constructed by the UnitOfWork itself, so only
/// <c>AddInfrastructureServices</c> is needed.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public const string DefaultDatabaseName = "AssetFlow";

    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        string connectionString,
        string databaseName = DefaultDatabaseName)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException("Database name is required.", nameof(databaseName));

        // Cosmos provider. EF Core maps the DbContext to one database and each DbSet to
        // one container inside it. Per-entity partition keys land in P0.0.4
        // (entity configurations); until then EF defaults every container's partition
        // key to /id, which is fine for the local emulator.
        //
        // No MigrationsAssembly() call: Cosmos has no relational migrations. Schema
        // provisioning happens via CosmosBootstrapper (IHostedService) at app start.
        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseCosmos(connectionString, databaseName));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}