using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// Seeds ASP.NET Core Identity users (and their role assignments) on first
/// boot of the application.
///
/// <para>
/// Why this exists separately from <see cref="SeedDataHostedService"/>:
/// the domain seed writes to the Cosmos-backed <c>AssetFlowDbContext</c>,
/// while Identity rows live in the SQLite-backed
/// <c>AssetFlowIdentityDbContext</c> (the P1.1 split — the Cosmos
/// provider cannot model Identity's <c>ConcurrencyStamp</c>). Keeping
/// the two seeds apart keeps the domain seed free of Identity
/// dependencies and leaves its existing tests untouched.
/// </para>
///
/// <para>
/// Why it exists at all: without it there is no way to sign in to a
/// local instance. <c>POST /api/auth/login</c> had no seeded
/// credentials, and the seeded <c>Employee</c> rows were not linked to
/// any Identity user — so even a hand-created account would resolve the
/// dashboard's scope to <c>"unknown"</c> instead of <c>"all"</c> or
/// <c>"self"</c>.
/// </para>
///
/// <para>
/// Each user is linked to a seeded <c>Employee</c> row by employee
/// number, which gives the role-scoped endpoints real data to work
/// with:
/// </para>
/// <list type="bullet">
///   <item><description>Admin (Alice) — <c>scope = "all"</c></description></item>
///   <item><description>Manager (Bob) — <c>scope = "team"</c>, manages Alice</description></item>
///   <item><description>Employee (Carlos) — <c>scope = "self"</c></description></item>
///   <item><description>Auditor (Diana) — <c>scope = "all"</c>, read-only</description></item>
/// </list>
///
/// <para>
/// Environment guard: only runs in <c>Development</c> or
/// <c>Testing</c>. Production must never be seeded.
/// </para>
///
/// <para>
/// Idempotent: a user that already exists (by email) is skipped, and
/// the role assignment is re-asserted so a user who lost a role gets it
/// back on the next boot.
/// </para>
/// </summary>
public class SeedUsersHostedService : IHostedService
{
    /// <summary>
    /// The shared development password for every seeded user. Local-only
    /// by construction — the seed is environment-guarded to
    /// Development/Testing, and this password satisfies the Identity
    /// policy configured in <c>IdentityServiceExtensions</c>
    /// (12+ chars, digit, lower, upper, non-alphanumeric, 4 unique).
    ///
    /// Documented in the repo README so a developer can sign in without
    /// reading source.
    /// </summary>
    public const string DefaultSeedPassword = "AssetFlow-Dev-Password-2026!";

    /// <summary>
    /// The seed users, in role order. <paramref name="EmployeeNumber"/>
    /// is the natural key that ties the Identity user to the domain
    /// <c>Employee</c> row seeded by <see cref="SeedDataHostedService"/>.
    /// </summary>
    private static readonly (UserRole Role, string Email, string EmployeeNumber, string DisplayName)[] SeedUsers =
    {
        (UserRole.Admin,    "alice.anderson@assetflow.example.com", "EMP-00001", "Alice Anderson"),
        (UserRole.Manager,  "bob.brown@assetflow.example.com",      "EMP-00002", "Bob Brown"),
        (UserRole.Employee, "carlos.cruz@assetflow.example.com",    "EMP-00003", "Carlos Cruz"),
        (UserRole.Auditor,  "diana.diaz@assetflow.example.com",     "EMP-00004", "Diana Diaz"),
    };

    private readonly IServiceProvider _services;
    private readonly ILogger<SeedUsersHostedService> _logger;
    private readonly IHostEnvironment _env;

    public SeedUsersHostedService(
        IServiceProvider services,
        ILogger<SeedUsersHostedService> logger,
        IHostEnvironment env)
    {
        _services = services;
        _logger = logger;
        _env = env;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_env.IsDevelopment() && !_env.IsEnvironment("Testing"))
        {
            _logger.LogInformation(
                "User seed: skipped (environment is '{Environment}', not Development/Testing).",
                _env.EnvironmentName);
            return;
        }

        using var scope = _services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();

        // The domain seed runs as a separate hosted service, registered
        // BEFORE this one, so the Employee rows already exist by the time
        // we get here. But hosted-service start ordering is only a
        // convention — if the domain seed was skipped or failed, we
        // degrade gracefully rather than crashing the host.
        var employeeIdsByNumber = await db.Employees
            .Select(e => new { e.EmployeeNumber.Value, e.Id })
            .ToDictionaryAsync(x => x.Value, x => x.Id, cancellationToken);

        var created = 0;
        foreach (var (role, email, employeeNumber, displayName) in SeedUsers)
        {
            if (await SeedUserAsync(users, roles, db, role, email, employeeNumber, displayName, employeeIdsByNumber, cancellationToken))
                created++;
        }

        if (created > 0)
        {
            _logger.LogInformation(
                "User seed: created {Count} user(s). Sign in with any of: {Emails}. " +
                "Password for all seeded users: {Password}",
                created,
                string.Join(", ", SeedUsers.Select(u => u.Email)),
                DefaultSeedPassword);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Creates one seeded user if it doesn't already exist, ensures the
    /// Identity role exists, assigns the role, and links the user to its
    /// domain <c>Employee</c> row. Returns true when a new user was
    /// created.
    /// </summary>
    private async Task<bool> SeedUserAsync(
        UserManager<ApplicationUser> users,
        RoleManager<ApplicationRole> roles,
        AssetFlowDbContext db,
        UserRole role,
        string email,
        string employeeNumber,
        string displayName,
        IReadOnlyDictionary<string, Guid> employeeIdsByNumber,
        CancellationToken ct)
    {
        // The Identity role row has to exist before it can be assigned.
        var roleName = role.ToString();
        if (!await roles.RoleExistsAsync(roleName))
        {
            var roleResult = await roles.CreateAsync(new ApplicationRole { Name = roleName });
            if (!roleResult.Succeeded)
            {
                _logger.LogError(
                    "User seed: could not create role '{Role}': {Errors}",
                    roleName,
                    string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                return false;
            }
        }

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Idempotent path: re-assert the role and the Employee link
            // so a partially-seeded database repairs itself.
            await EnsureRoleAsync(users, existing, roleName);
            await EnsureEmployeeLinkAsync(users, db, existing, employeeNumber, employeeIdsByNumber, ct);
            return false;
        }

        employeeIdsByNumber.TryGetValue(employeeNumber, out var employeeId);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            // P3.2: the link that lets the role-scoped endpoints
            // (dashboard, my-assignments, team-assignments) resolve the
            // caller to an Employee row. Null when the domain seed
            // hasn't run — the user can still sign in, they just see
            // scope "unknown".
            EmployeeId = employeeId == Guid.Empty ? null : employeeId,
        };

        var createResult = await users.CreateAsync(user, DefaultSeedPassword);
        if (!createResult.Succeeded)
        {
            _logger.LogError(
                "User seed: could not create user '{Email}': {Errors}",
                email,
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
            return false;
        }

        await EnsureRoleAsync(users, user, roleName);

        _logger.LogInformation(
            "User seed: created {Role} user '{Email}' (employee {EmployeeNumber}).",
            roleName, email, employeeNumber);
        return true;
    }

    /// <summary>Adds the user to the role if not already a member.</summary>
    private static async Task EnsureRoleAsync(
        UserManager<ApplicationUser> users,
        ApplicationUser user,
        string roleName)
    {
        if (await users.IsInRoleAsync(user, roleName))
            return;

        var result = await users.AddToRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            // Non-fatal: the user can still authenticate, they just
            // won't satisfy role-gated policies.
            throw new InvalidOperationException(
                $"Could not assign role '{roleName}' to '{user.Email}': " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    /// <summary>
    /// Points the user at its domain <c>Employee</c> row when the link
    /// is missing. The lookup is by employee number (the natural key),
    /// not by id, because the two stores are seeded independently and the
    /// Employee's <c>Guid</c> differs per database.
    /// </summary>
    private static async Task EnsureEmployeeLinkAsync(
        UserManager<ApplicationUser> users,
        AssetFlowDbContext db,
        ApplicationUser user,
        string employeeNumber,
        IReadOnlyDictionary<string, Guid> employeeIdsByNumber,
        CancellationToken ct)
    {
        if (user.EmployeeId.HasValue)
            return;

        if (!employeeIdsByNumber.TryGetValue(employeeNumber, out var employeeId))
        {
            // The domain seed hasn't run (or the employee was removed).
            // Leave the link null — the user signs in with scope
            // "unknown" instead of failing to start.
            return;
        }

        user.EmployeeId = employeeId;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not link '{user.Email}' to employee {employeeNumber}: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
