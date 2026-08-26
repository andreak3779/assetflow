using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// Hosted service that ensures the Cosmos database (and its containers)
/// exist on application start.
///
/// Cosmos has no relational migrations, so the equivalent of
/// <c>db.Database.Migrate()</c> is <c>db.Database.EnsureCreatedAsync()</c>.
/// It is idempotent: no-op when the database already exists.
///
/// Each entity's container name and partition key are pulled from the EF model
/// metadata (i.e. from the <c>IEntityTypeConfiguration&lt;T&gt;</c> files), so
/// this log line is a useful smoke test that the configurations are loaded.
///
/// Seeding (4 categories, 2 vendors, ...) is intentionally NOT done here —
/// that is <see cref="SeedDataHostedService"/> in P0.0.6.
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

        _logger.LogInformation("Cosmos: ensuring database '{Database}' exists...", db.Database.GetDbConnection().Database);

        var created = await db.Database.EnsureCreatedAsync(cancellationToken);

        _logger.LogInformation(created
            ? "Cosmos: database created."
            : "Cosmos: database already existed.");

        // Walk the model and report each container with its partition key.
        // Anything missing here would mean a configuration wasn't loaded.
        var entityTypes = db.Model.GetEntityTypes()
            .Where(et => et.GetTableName() is not null) // skip Identity entities (no container mapping)
            .OrderBy(et => et.GetTableName());

        _logger.LogInformation("Cosmos: {Count} domain containers in model:", entityTypes.Count());
        foreach (var et in entityTypes)
        {
            var containerName = et.GetTableName();
            // GetPartitionKeyPropertyName lives on the Cosmos extension methods.
            var partitionProperty = et.GetPartitionKeyPropertyName();
            var partitionDisplay = partitionProperty ?? "(default /id)";
            _logger.LogInformation("  - {Container,-20} partition = /{Partition}", containerName, partitionDisplay);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
