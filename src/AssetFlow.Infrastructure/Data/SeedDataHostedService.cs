using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Infrastructure.Data;

/// <summary>
/// Seeds reference data on first boot of the application. Idempotent:
/// re-running against a populated database is a no-op (each seed checks
/// for the natural key before adding).
///
/// Scope (per docs/AssetFlow_STATUS.md P0.0.6):
///   - 4 categories  (Laptop, Monitor, Phone, Other)
///   - 2 vendors     (Dell, Apple)
///   - 2 departments (Engineering, Operations)
///   - 4 employees   (Alice/Bob/Carlos/Diana — Admin/Manager/Operator/Viewer placeholders)
///   - 5 assets      (mix of Available / Assigned / UnderMaintenance)
///   - 2 active assignments
///
/// Environment guard: only runs in <c>Development</c> or <c>Testing</c>.
/// Production must never be seeded — real data goes through the API.
///
/// User seeding caveat: <c>ApplicationUser</c> rows cannot be seeded
/// through the Cosmos provider because Identity is not supported. The
/// seed logs a clear line about this; P1.1 will wire Identity against
/// a SQLite <c>AssetFlowIdentityDbContext</c>.
/// </summary>
public class SeedDataHostedService : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<SeedDataHostedService> _logger;
    private readonly IHostEnvironment _env;

    public SeedDataHostedService(
        IServiceProvider services,
        ILogger<SeedDataHostedService> logger,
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
                "Seed: skipped (environment is '{Environment}', not Development/Testing).",
                _env.EnvironmentName);
            return;
        }

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssetFlowDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var categoriesAdded = await SeedCategoriesAsync(db, ct: cancellationToken);
        var vendorsAdded    = await SeedVendorsAsync(db, ct: cancellationToken);
        var departmentsAdded = await SeedDepartmentsAsync(db, ct: cancellationToken);
        var employeesAdded  = await SeedEmployeesAsync(db, ct: cancellationToken);
        var assetsAdded     = await SeedAssetsAsync(db, clock, ct: cancellationToken);
        var assignmentsAdded = await SeedAssignmentsAsync(db, clock, ct: cancellationToken);

        var total = categoriesAdded + vendorsAdded + departmentsAdded
                  + employeesAdded + assetsAdded + assignmentsAdded;

        _logger.LogInformation(
            "Seed: complete. Added {Total} rows " +
            "(categories: {C}, vendors: {V}, departments: {D}, " +
            "employees: {E}, assets: {A}, assignments: {As}).",
            total, categoriesAdded, vendorsAdded, departmentsAdded,
            employeesAdded, assetsAdded, assignmentsAdded);

        _logger.LogInformation(
            "Seed: note — ApplicationUser rows not seeded. " +
            "Cosmos provider doesn't support Identity tables; " +
            "P1.1 will add a SQLite AssetFlowIdentityDbContext.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // --- Categories ----------------------------------------------------

    private async Task<int> SeedCategoriesAsync(AssetFlowDbContext db, CancellationToken ct)
    {
        var seeds = new (string Name, string Description)[]
        {
            ("Laptop",  "Portable computers — notebooks, ultrabooks, workstations"),
            ("Monitor", "External displays and monitors"),
            ("Phone",   "Mobile phones and smartphones"),
            ("Other",   "Anything that doesn't fit the other categories"),
        };

        return await SeedCollectionAsync(
            db, db.Categories, seeds, c => c.Name,
            s => Category.Create(s.Name, s.Description),
            "categories", ct);
    }

    // --- Vendors -------------------------------------------------------

    private async Task<int> SeedVendorsAsync(AssetFlowDbContext db, CancellationToken ct)
    {
        var seeds = new (string Name, string Email, string Phone)[]
        {
            ("Dell",  "sales@dell.example.com",     "+1-800-DELL-001"),
            ("Apple", "business@apple.example.com", "+1-800-APL-002"),
        };

        return await SeedCollectionAsync(
            db, db.Vendors, seeds, v => v.Name,
            s => Vendor.Create(s.Name, s.Email, s.Phone),
            "vendors", ct);
    }

    // --- Departments ---------------------------------------------------

    private async Task<int> SeedDepartmentsAsync(AssetFlowDbContext db, CancellationToken ct)
    {
        var seeds = new (string Name, string Code)[]
        {
            ("Engineering", "ENG"),
            ("Operations",  "OPS"),
        };

        return await SeedCollectionAsync(
            db, db.Departments, seeds, d => d.Code,
            s => Department.Create(s.Name, s.Code),
            "departments", ct);
    }

    // --- Employees -----------------------------------------------------

    private async Task<int> SeedEmployeesAsync(AssetFlowDbContext db, CancellationToken ct)
    {
        // P2.5: wire one manager per department so the team-assignments
        // feature has real data on first boot. Two-pass because the
        // manager's Id isn't known until the first seed pass commits.
        //
        //   Engineering (Bob is manager)
        //     ├── Alice (EMP-00001)
        //     └── (no second direct report in the seed)
        //   Operations  (Carlos is manager)
        //     └── Diana (EMP-00004)
        var seeds = new (string FirstName, string LastName, string Email, string Number)[]
        {
            ("Alice",  "Anderson", "alice.anderson@assetflow.example.com", "EMP-00001"),
            ("Bob",    "Brown",    "bob.brown@assetflow.example.com",      "EMP-00002"),
            ("Carlos", "Cruz",     "carlos.cruz@assetflow.example.com",    "EMP-00003"),
            ("Diana",  "Diaz",     "diana.diaz@assetflow.example.com",     "EMP-00004"),
        };

        var added = await SeedCollectionAsync(
            db, db.Employees, seeds, e => e.EmployeeNumber.Value,
            s => Employee.Create(s.FirstName, s.LastName, s.Email,
                                 EmployeeNumber.Create(s.Number)),
            "employees", ct);

        // Second pass: wire manager + department links. Only runs if the
        // first pass added at least one row (otherwise the rows are
        // already seeded and the FKs should already be set from a
        // previous boot — the updates below are idempotent so it's safe
        // either way, but skipping when nothing changed keeps the seed
        // log quiet on subsequent boots).
        if (added > 0)
            await WireEmployeeOrgStructureAsync(db, ct);

        return added;
    }

    /// <summary>
    /// Wires the seeded employees to their departments and managers.
    /// Idempotent — safe to run on every boot, but only called from
    /// the employee seed step when at least one row was added.
    /// </summary>
    private async Task WireEmployeeOrgStructureAsync(AssetFlowDbContext db, CancellationToken ct)
    {
        var engineering = await db.Departments.FirstOrDefaultAsync(d => d.Code == "ENG", ct);
        var operations  = await db.Departments.FirstOrDefaultAsync(d => d.Code == "OPS", ct);

        var bob    = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeNumber.Value == "EMP-00002", ct);
        var carlos = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeNumber.Value == "EMP-00003", ct);
        var alice  = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeNumber.Value == "EMP-00001", ct);
        var diana  = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeNumber.Value == "EMP-00004", ct);

        if (engineering is not null && bob is not null)
            engineering.SetManager(bob.Id);
        if (operations is not null && carlos is not null)
            operations.SetManager(carlos.Id);

        if (alice is not null)
        {
            alice.SetManager(bob?.Id);
            // P3.7 — Employee.DepartmentId is wired here. It previously
            // was not, because the seed created employees in a first pass
            // (before the departments' managers were known) and had no
            // public setter to fix it up afterwards.
            //
            // The gap mattered: GetAssignmentsByDepartmentReportHandler
            // groups employees by DepartmentId, so with the link missing
            // every department reported Headcount = 0 and
            // ActiveAssignments = 0 — the P4 dashboard's bar chart
            // rendered empty even though the seed had a full org chart.
            if (engineering is not null)
                alice.SetDepartment(engineering.Id);
        }
        if (diana is not null)
        {
            diana.SetManager(carlos?.Id);
            if (operations is not null)
                diana.SetDepartment(operations.Id);
        }

        await db.SaveChangesAsync(ct);
    }

    // --- Assets --------------------------------------------------------

    private async Task<int> SeedAssetsAsync(
        AssetFlowDbContext db, IDateTimeProvider clock, CancellationToken ct)
    {
        var laptop  = db.Categories.FirstOrDefault(c => c.Name == "Laptop");
        var monitor = db.Categories.FirstOrDefault(c => c.Name == "Monitor");
        var phone   = db.Categories.FirstOrDefault(c => c.Name == "Phone");
        var dell    = db.Vendors.FirstOrDefault(v => v.Name == "Dell");
        var apple   = db.Vendors.FirstOrDefault(v => v.Name == "Apple");
        var alice   = db.Employees.FirstOrDefault(e => e.EmployeeNumber.Value == "EMP-00001");

        if (laptop is null || monitor is null || phone is null || dell is null || apple is null)
        {
            _logger.LogWarning("Seed: assets skipped — categories/vendors missing.");
            return 0;
        }
        if (alice is null)
        {
            _logger.LogWarning("Seed: assets skipped — Alice (seed employee) missing.");
            return 0;
        }

        // Tags are the natural key; AST-00002 is the one we'll AssignTo
        // Alice. AST-00004 is the UnderMaintenance one.
        var existingTags = await db.Assets.Select(a => a.Tag.Value).ToListAsync(ct);
        if (existingTags.Contains("AST-00001")
            && existingTags.Contains("AST-00002")
            && existingTags.Contains("AST-00003")
            && existingTags.Contains("AST-00004")
            && existingTags.Contains("AST-00005"))
        {
            return 0; // already seeded
        }

        var added = 0;
        async Task AddAsync(string tag, string name, Guid categoryId, Guid? vendorId, Action<Asset>? postCreate = null)
        {
            if (existingTags.Contains(tag)) return;
            var asset = Asset.Create(AssetTag.Create(tag), name, vendorId, categoryId);
            postCreate?.Invoke(asset);
            await db.Assets.AddAsync(asset, ct);
            existingTags.Add(tag);
            added++;
        }

        await AddAsync("AST-00001", "Dell Latitude 5540",    laptop.Id,  dell.Id);
        await AddAsync("AST-00002", "Apple MacBook Pro 14",  laptop.Id,  apple.Id);
        await AddAsync("AST-00003", "Dell U2723QE 27-inch",  monitor.Id, dell.Id);
        await AddAsync("AST-00004", "Apple iPhone 15 Pro",   phone.Id,   apple.Id,
                       a => a.SendToMaintenance());
        await AddAsync("AST-00005", "Apple Studio Display",  monitor.Id, apple.Id);

        // Save so the next seed step (assignments) can resolve the assets
        // by tag via EF's tracker. Without this flush, the
        // assignments step's `db.Assets.FirstOrDefault(a => a.Tag.Value == ...)`
        // hits the database and sees no rows — EF Core's change tracker
        // holds the new entities in memory but un-flushed adds are
        // invisible to subsequent queries on the same DbContext.
        if (added > 0)
            await db.SaveChangesAsync(ct);

        if (added > 0)
            _logger.LogInformation("Seed: assets — added {Count}.", added);
        return added;
    }

    // --- Assignments ---------------------------------------------------

    private async Task<int> SeedAssignmentsAsync(
        AssetFlowDbContext db, IDateTimeProvider clock, CancellationToken ct)
    {
        var alice = db.Employees.FirstOrDefault(e => e.EmployeeNumber.Value == "EMP-00001");
        var macbook = db.Assets.FirstOrDefault(a => a.Tag.Value == "AST-00002");

        if (alice is null || macbook is null)
        {
            _logger.LogWarning("Seed: assignments skipped — employee or asset missing.");
            return 0;
        }

        // Idempotency: don't add a duplicate active assignment for the
        // same asset.
        var exists = await db.AssetAssignments
            .AnyAsync(a => a.AssetId == macbook.Id && a.ReturnedAt == null, ct);
        if (exists) return 0;

        var assignment = new AssetAssignment(
            macbook.Id,
            alice.Id,
            "seed-script",
            clock);
        await db.AssetAssignments.AddAsync(assignment, ct);

        // Flip the asset's status so the dashboard endpoint shows a
        // realistic Available/Assigned split on first boot. The entity
        // method is the right surface — it sets AssignedToEmployeeId
        // and updates the status in one call (bug #1 fix).
        var trackedMacbook = await db.Assets.FirstAsync(a => a.Id == macbook.Id, ct);
        trackedMacbook.AssignTo(alice.Id);
        await db.SaveChangesAsync(ct);

        _logger.LogInformation("Seed: assignments — added 1 (Alice ← MacBook Pro).");
        return 1;
    }

    // --- Helpers -------------------------------------------------------

    /// <summary>
    /// Generic idempotent seed: for each seed tuple, skip if a row with
    /// the same natural key already exists, otherwise add it and save
    /// immediately so subsequent seeds can see the rows. Returns the
    /// number of rows actually added.
    /// </summary>
    private async Task<int> SeedCollectionAsync<TEntity, TSeed>(
        AssetFlowDbContext db,
        DbSet<TEntity> dbSet,
        IEnumerable<TSeed> seeds,
        Func<TEntity, string> naturalKeySelector,
        Func<TSeed, TEntity> factory,
        string label,
        CancellationToken ct)
        where TEntity : class
    {
        var existing = await dbSet.Select(e => naturalKeySelector(e)).ToListAsync(ct);

        var added = 0;
        foreach (var seed in seeds)
        {
            var key = naturalKeySelector(factory(seed));
            if (existing.Contains(key))
                continue;

            await dbSet.AddAsync(factory(seed), ct);
            existing.Add(key);
            added++;
        }

        // Save immediately so the next seed step (e.g. assets needs
        // categories) can see the rows. EF Core's change tracker holds
        // them in memory but `dbSet.Where(...)` queries the database
        // by default, so an unflushed set is invisible to later steps.
        if (added > 0)
            await db.SaveChangesAsync(ct);

        if (added > 0)
            _logger.LogInformation("Seed: {Label} — added {Count}.", label, added);
        return added;
    }
}
