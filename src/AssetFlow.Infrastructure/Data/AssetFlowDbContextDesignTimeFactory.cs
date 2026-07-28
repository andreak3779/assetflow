using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// Design-time factory for <see cref="AssetFlowDbContext"/>. Used by
/// <c>dotnet ef</c> to construct a DbContext without booting the full
/// ASP.NET Core host (which would fail because the EF repository
/// implementations are not yet wired — that's Week 3).
/// The connection string here is only used at design time; runtime
/// reads it from appsettings.
/// </summary>
public class AssetFlowDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AssetFlowDbContext>
{
    public AssetFlowDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseSqlite(
                "Data Source=assetflow.db",
                b => b.MigrationsAssembly("AssetFlow.Infrastructure"))
            .Options;

        return new AssetFlowDbContext(options);
    }
}