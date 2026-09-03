using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Identity-only DbContext. Holds <see cref="ApplicationUser"/>,
/// <see cref="ApplicationRole"/>, and the standard ASP.NET Core Identity
/// join tables (AspNetUserRoles, AspNetUserClaims, etc.).
///
/// P1.1: the previous design used a single <c>AssetFlowDbContext</c>
/// that derived from <see cref="IdentityDbContext{TUser}"/>, which
/// caused two problems:
///   1. The Cosmos EF provider rejects Identity's
///      <c>ConcurrencyStamp</c> property as a concurrency token
///      (Cosmos only supports <c>_etag</c>).
///   2. Identity has relational FK semantics that Cosmos can't model.
/// Splitting the contexts keeps each provider happy: domain entities
/// on Cosmos, Identity tables on SQLite (in dev and tests).
///
/// Production note: the SQLite connection string is committed to
/// <c>appsettings.json</c> for the portfolio app — there's no
/// production deploy. A real production environment would override
/// <c>ConnectionStrings__AssetFlowIdentityDb</c> with a managed SQL
/// instance.
/// </summary>
public class AssetFlowIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    public AssetFlowIdentityDbContext(DbContextOptions<AssetFlowIdentityDbContext> options)
        : base(options)
    {
    }

    // Shadow the base IdentityDbContext's `IdentityRole` DbSet with the
    // concrete `ApplicationRole` so that `RoleManager<ApplicationRole>`
    // can resolve a DbSet from the model. The base class registers
    // `Roles` as `DbSet<IdentityRole>` which doesn't see `ApplicationRole`
    // in the model — this `new` declaration narrows the type.
    public new DbSet<ApplicationRole> Roles => Set<ApplicationRole>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ASP.NET Core Identity's default table names (AspNetUsers,
        // AspNetRoles, etc.) are kept — they're conventional and
        // tooling expects them.
    }
}
