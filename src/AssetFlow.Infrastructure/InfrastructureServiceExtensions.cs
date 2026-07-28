using AssetFlow.Application.Abstractions;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Infrastructure;

/// <summary>
/// DI registration for the Infrastructure layer:
/// the EF Core DbContext and the concrete UnitOfWork implementation.
/// Repositories are constructed by the UnitOfWork itself, so only
/// <c>AddInfrastructureServices</c> is needed.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AssetFlowDbContext>(options =>
            options.UseSqlite(
                connectionString,
                b => b.MigrationsAssembly(typeof(AssetFlowDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}