using Microsoft.EntityFrameworkCore;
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
/// Per-entity partition keys are declared in the <c>IEntityTypeConfiguration&lt;T&gt;</c>
/// files (added in P0.0.4). Until then EF defaults every container's partition
/// key to <c>/id</c>, which is fine for the local emulator.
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

        if (created)
            _logger.LogInformation("Cosmos: database created.");
        else
            _logger.LogInformation("Cosmos: database already existed.");

        // List the entity sets the model discovered. Useful to verify that the
        // entity configurations are being picked up and to confirm at a glance
        // which containers will be provisioned on first write.
        var containers = new[]
        {
            nameof(AssetFlowDbContext.Assets),
            nameof(AssetFlowDbContext.AssetAssignments),
            nameof(AssetFlowDbContext.AssetIssues),
            nameof(AssetFlowDbContext.Categories),
            nameof(AssetFlowDbContext.Departments),
            nameof(AssetFlowDbContext.Employees),
            nameof(AssetFlowDbContext.MaintenanceRecords),
            nameof(AssetFlowDbContext.Vendors),
        };
        _logger.LogInformation("Cosmos: {Count} domain containers in model: {Containers}",
            containers.Length, string.Join(", ", containers));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
