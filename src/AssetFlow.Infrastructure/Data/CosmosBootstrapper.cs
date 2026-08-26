using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// Hosted service that ensures the database (and its containers) exist
/// on application start.
///
/// Originally named for the P0.0 Cosmos pivot; now provider-aware so the
/// integration tests can run against SQLite when the Cosmos emulator
/// isn't reachable. In both cases, <c>EnsureCreatedAsync</c> is the
/// substitute for relational migrations — Cosmos has no migrations, and
/// the SQLite test fallback has no migrations either (the original
/// EF migrations were deleted in the P0.0 pivot).
///
/// P0.0.6 (the reference-data seed) is owned by a separate
/// <c>SeedDataHostedService</c> and is intentionally NOT here.
/// </summary>
public class CosmosBootstrapper : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<CosmosBootstrapper> _logger;

    public CosmosBootstrapper(IServiceProvider services, ILogger<CosmosBootstrapper> logger)
    {
        _services = services;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        var providerName = db.Database.ProviderName ?? string.Empty;
        var isCosmos = providerName.Contains("Cosmos", StringComparison.OrdinalIgnoreCase);

        if (isCosmos)
        {
            var created = await db.Database.EnsureCreatedAsync(cancellationToken);

            _logger.LogInformation(created
                ? "Cosmos: database created ({Provider})."
                : "Cosmos: database already existed ({Provider}).",
                providerName);

            // Walk the model and log each container + its partition key.
            // Anything missing here means a configuration wasn't loaded.
            var entityTypes = db.Model.GetEntityTypes()
                .Where(et => et.GetTableName() is not null)
                .OrderBy(et => et.GetTableName())
                .ToList();

            _logger.LogInformation(
                "Cosmos: {Count} domain containers in model.",
                entityTypes.Count);

            foreach (var et in entityTypes)
            {
                var containerName = et.GetTableName();
                var partitionProperty = et.GetPartitionKeyPropertyName();
                var partitionDisplay = partitionProperty ?? "(default /id)";
                _logger.LogInformation(
                    "  - {Container,-20} partition = /{Partition}",
                    containerName, partitionDisplay);
            }
        }
        else
        {
            // SQLite fallback (integration tests only — production runs on
            // Cosmos). EnsureCreated synthesises the schema from the model.
            _logger.LogInformation(
                "{Provider}: synthesising schema via EnsureCreated.",
                providerName);
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
