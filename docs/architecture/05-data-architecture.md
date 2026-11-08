# 05 — Data Architecture

> Where the data lives, how it's partitioned, why there are two
> stores, and how the audit trail is captured.

## The two stores

```mermaid
graph TB
    subgraph CosmosDB["🗄️ Azure Cosmos DB Emulator (Docker)"]
        direction LR
        DB[("database<br/><b>AssetFlow</b>")]
        C1["Assets<br/>/id"]
        C2["AssetAssignments<br/>/assetId"]
        C3["AssetIssues<br/>/assetId"]
        C4["MaintenanceRecords<br/>/assetId"]
        C5["Employees<br/>/id"]
        C6["Departments<br/>/id"]
        C7["Categories<br/>/id"]
        C8["Vendors<br/>/id"]
        C9["AuditLogs<br/>/entityName"]
        DB --- C1 & C2 & C3 & C4 & C5 & C6 & C7 & C8 & C9
    end

    subgraph SqliteDB["🗄️ SQLite file — assetflow-identity.db"]
        direction LR
        S1["AspNetUsers"]
        S2["AspNetRoles"]
        S3["AspNetUserRoles"]
        S4["AspNetUserClaims"]
        S5["AspNetUserLogins"]
        S6["AspNetUserTokens"]
        S7["AspNetRoleClaims"]
    end

    API["AssetFlow API"] -->|"UseCosmos()"| CosmosDB
    API -->|"UseSqlite()"| SqliteDB

    classDef cos fill:#e8eef7,stroke:#4a6fa5
    classDef sql fill:#fdf3e6,stroke:#c98a2e
    class C1,C2,C3,C4,C5,C6,C7,C8,C9,DB cos
    class S1,S2,S3,S4,S5,S6,S7 sql
```

### Why the split

**ASP.NET Core Identity cannot live on the Cosmos provider.** Its
`ConcurrencyStamp` is configured as a concurrency token, and the
Cosmos provider only accepts `_etag` as one. Rather than fight
that, Identity gets its own relational store.

The consequence: **no foreign keys between the two stores.** The
link from a login to an employee is `ApplicationUser.EmployeeId` →
`Employee.Id`, resolved at runtime by `EmployeeRepository`. That's
the only bridge, and it's why that repository takes a
`UserManager<ApplicationUser>` — it needs to read from both sides.

The alternative — a custom `IUserStore<ApplicationUser>` over
Cosmos — is tracked but out of scope (decision #2 in
[`08-decisions.md`](./08-decisions.md)).

## The nine containers

| Container | Partition key | Why |
|---|---|---|
| `Assets` | `/id` | the dominant read pattern is "load this asset by id"; key == partition keeps that a single-partition read |
| `AssetAssignments` | `/assetId` | every read is in the context of an asset — detail page, history list, "is it currently assigned?" |
| `AssetIssues` | `/assetId` | issues are read alongside their asset |
| `MaintenanceRecords` | `/assetId` | maintenance is read alongside the asset |
| `Employees` | `/id` | lookup table |
| `Departments` | `/id` | lookup table |
| `Categories` | `/id` | lookup table |
| `Vendors` | `/id` | lookup table |
| `AuditLogs` | `/entityName` | all rows for one entity type co-locate, so "show me this asset's history" is one partition scan |

### The partition-key trade-off

Partitioning `AssetAssignments` by `/assetId` makes asset-scoped
reads cheap, and makes *some* queries expensive:

| Query | Cost |
|---|---|
| "assignments for asset X" | single partition ✅ |
| "active assignments for employee Y" | cross-partition ⚠️ |
| "all active assignments" | cross-partition ⚠️ |

That's a deliberate trade: the assignment *history* page almost
always starts from an asset, so `/assetId` wins. The cross-partition
queries are bounded (one team, one employee) and the volumes are
small.

## Why no `GroupBy`

**The Cosmos EF provider does not reliably translate `GROUP BY`
across partitions.** This single constraint shapes several
repositories.

The workaround is a **per-key `Count` fan-out**: one `Count`
query per key, awaited in parallel with `Task.WhenAll`. Each
query compiles to a single-partition scan, which the provider
handles correctly.

```mermaid
graph LR
    A["GetCountByStatusAsync"] --> B["Count(Status = Available)"]
    A --> C["Count(Status = Assigned)"]
    A --> D["Count(Status = UnderMaintenance)"]
    A --> E["Count(Status = Retired)"]
    A --> F["Count(Status = Disposed)"]
    B & C & D & E & F --> G["Task.WhenAll<br/>→ Dictionary&lt;AssetStatus,int&gt;"]
```

Three repositories use this pattern:

| Method | Fans out over |
|---|---|
| `AssetRepository.GetCountByStatusAsync` | the 5 `AssetStatus` values |
| `AssetRepository.GetCountByStatusForAssignedAssetsAsync` | the 5 statuses, scoped to the assets a set of employees holds |
| `AssetAssignmentRepository.GetActiveCountsByEmployeeIdsAsync` | one `Count` per employee id |

The `Assets` container is partitioned by `/id`, so each of those
`Count` queries is a single-partition scan. For an org with
dozens of assets this is cheap; at a million assets it would not
be. That trade is acceptable for a portfolio sample and is called
out in [`08-decisions.md`](./08-decisions.md).

## Schema provisioning

Cosmos has **no relational migrations**. The equivalent is
`CosmosBootstrapper`, an `IHostedService` that runs at startup:

```mermaid
graph TD
    A["CosmosBootstrapper.StartAsync"] --> B["AssetFlowDbContext"]
    B --> C{"Provider is Cosmos?"}
    C -->|"yes"| D["Database.EnsureCreatedAsync()<br/>creates database + 9 containers"]
    C -->|"no — SQLite test fallback"| E["Database.EnsureCreatedAsync()<br/>synthesises schema from the model"]
    A --> F["AssetFlowIdentityDbContext"]
    F --> G["Database.EnsureCreatedAsync()<br/>Identity tables on SQLite"]
```

`EnsureCreatedAsync()` is idempotent — a no-op on subsequent boots.
The EF **migrations folder was deleted** in the P0.0 pivot; the
model snapshot *is* the schema document.

`CosmosBootstrapper` also walks the model at startup and logs every
container with its partition key:

```
Cosmos: 9 domain containers in model.
  - Assets               partition = /Id
  - AssetAssignments     partition = /AssetId
  - AssetIssues          partition = /AssetId
  ...
```

That log line is the quickest way to confirm the model and the
containers agree.

## The entity configurations

Each entity has an `IEntityTypeConfiguration<T>` in
`Infrastructure/Data/Configurations/`. They're applied by
`ApplyConfigurationsFromAssembly` in `OnModelCreating`.

```mermaid
graph LR
    A["AssetConfiguration"] --> A1["ToContainer: Assets"]
    A --> A2["HasPartitionKey: a.Id"]
    A --> A3["HasKey: a.Id"]
    A --> A4["OwnsOne: a.Tag<br/>embedded sub-document"]
    A --> A5["max lengths + required flags"]

    B["EmployeeConfiguration"] --> B1["ToContainer: Employees"]
    B --> B2["HasPartitionKey: e.Id"]
    B --> B3["e.Id .ValueGeneratedNever()"]
```

Two patterns worth noting:

**Value objects are embedded, not separate containers.**
`AssetTag` is configured with `OwnsOne`, so it's stored as a
sub-document on the Asset rather than in its own container. Same
for `EmployeeNumber`.

**`Guid` ids are `ValueGeneratedNever()`.** The Domain assigns
them in the factory (`Guid.NewGuid()`), so EF must not try to
generate one. Without this, EF would overwrite the id.

## The audit trail

The audit rows are written by a `SaveChangesAsync` override on
`AssetFlowDbContext`, not by any handler.

```mermaid
sequenceDiagram
    participant H as Handler
    participant U as UnitOfWork
    participant D as AssetFlowDbContext
    participant CT as ChangeTracker
    participant A as AuditLog

    H->>U: SaveChangesAsync()
    U->>D: SaveChangesAsync(ct)
    D->>CT: scan tracked entries
    CT-->>D: Added / Modified / Removed
    Note over D: filter: auditable entity types,<br/>excluding AuditLog itself
    loop each entry
        D->>A: ForAddedOrRemoved / ForModified
        D->>D: AuditLogs.Add(row)
    end
    D->>D: base.SaveChangesAsync()
    Note over D: entity write + audit row<br/>in the same operation
```

### The overload trap

EF Core routes the parameterless `SaveChanges()` **through**
`SaveChanges(bool acceptAllChangesOnSuccess)`. If both overloads
ran the audit pass, every change would be audited twice. So:

```csharp
public override int SaveChanges()
{
    ApplyAudit();              // ← owns the audit pass
    return base.SaveChanges();
}

public override int SaveChanges(bool acceptAllChangesOnSuccess)
    => base.SaveChanges(acceptAllChangesOnSuccess);   // ← no audit pass
```

The same pattern applies to the async pair. This is the kind of
detail you only discover by reading EF Core's source.

### What gets audited

Eight auditable entity types — everything except `AuditLog` itself.
Skipping `AuditLog` is the recursion guard: auditing the audit
trail would generate audit rows about audit rows, forever.

| Action | Recorded |
|---|---|
| Added | full snapshot of the entity's properties |
| Removed | full snapshot of the entity's properties |
| Modified | a JSON diff of only the changed properties |

`UserId` comes from `IUserContext`; it's null for background jobs
and seed data, where there's no caller to attribute the change to.

JSON blobs are truncated to a maximum length so a single document
stays well under Cosmos's 2 MB item limit.

## The repositories

Eight repositories, one per aggregate, all thin over
`AssetFlowDbContext`.

| Repository | DbSet |
|---|---|
| `AssetRepository` | `Assets` |
| `AssetAssignmentRepository` | `AssetAssignments` |
| `AssetIssueRepository` | `AssetIssues` |
| `MaintenanceRecordRepository` | `MaintenanceRecords` |
| `EmployeeRepository` | `Employees` (+ `UserManager` for the identity bridge) |
| `DepartmentRepository` | `Departments` |
| `CategoryRepository` | `Categories` |
| `VendorRepository` | `Vendors` |
| `UnitOfWork` | composes the above |

`UnitOfWork` constructs the repositories in its constructor and
exposes them as the `IUnitOfWork` interface. It's registered
`Scoped`, so all nine share one `DbContext` — and therefore one
change tracker, and therefore one audit pass.

### A Cosmos-specific ordering quirk

SQLite cannot translate `ORDER BY` on `DateTimeOffset`, so
`AssetAssignmentRepository` fetches unordered and sorts **in
memory**:

```csharp
// P3.4 / C7: we used to OrderByDescending(a => a.AssignedAt) at
// the SQL store. SQLite can't translate DateTimeOffset in ORDER
// BY, so the query failed at runtime. Order in-memory.
var rows = await _db.AssetAssignments
    .Where(a => a.ReturnedAt == null && ids.Contains(a.EmployeeId))
    .ToListAsync(cancellationToken);
return rows.OrderByDescending(a => a.AssignedAt).ToList();
```

This bug bit twice — once in `AssetAssignmentRepository` and once
in `AssetIssueRepository` (Pass D). Both were 500s in the SQLite
fallback only; Cosmos handled the `ORDER BY` fine. The in-memory
sort is safe here because the result sets are bounded (one asset,
one employee, one team).

## The test path

The integration tests run against **SQLite**, not Cosmos, unless
the emulator is reachable.

```mermaid
graph TD
    A["AssetFlowApiFactory"] --> B{"Cosmos emulator<br/>reachable on :8081?"}
    B -->|yes| C["UseCosmos()<br/>real containers"]
    B -->|no| D["UseSqlite()<br/>temp file"]
    C --> E["Cosmos-backed tests"]
    D --> F["SQLite-backed tests"]
    E --> G["SeededAuthIntegrationTests<br/>real seed + real JWT"]
    F --> G
```

| Path | Configuration |
|---|---|
| Production / local dev | `UseCosmos(connectionString, "AssetFlow")` |
| Integration test fallback | `UseSqlite(temp file)` |

Both paths use the same `AssetFlowDbContext` and the same model
configurations, so the tests exercise the real schema. The
difference is only the provider.

`SqliteOnlyFactAttribute` skips a test when the emulator **is**
reachable — the seed tests would otherwise pollute the live
containers with test data. That attribute probes port 8081 with a
500 ms TCP timeout, mirroring the fixture's own probe.

## The identity schema

Standard ASP.NET Core Identity on SQLite:

| Table | Holds |
|---|---|
| `AspNetUsers` | user, password hash, `EmployeeId` (FK into Cosmos), `RefreshToken`, `RefreshTokenExpiry` |
| `AspNetRoles` | the four roles |
| `AspNetUserRoles` | user ↔ role |
| `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims` | Identity's standard tables |

`ApplicationUser` extends `IdentityUser` with exactly three extra
fields:

| Field | Purpose |
|---|---|
| `EmployeeId` | nullable link to a Cosmos `Employee` — what makes role-scoped dashboards work |
| `RefreshToken` | the current refresh token (rotated on every issue) |
| `RefreshTokenExpiry` | when it stops working |

## Cross-store lookup

The one query that spans both stores:

```mermaid
sequenceDiagram
    participant H as Handler
    participant R as EmployeeRepository
    participant U as UserManager (SQLite)
    participant Db as AssetFlowDbContext (Cosmos)

    H->>R: GetByUserIdAsync(userId)
    R->>U: FindByIdAsync(userId)
    U-->>R: ApplicationUser { EmployeeId }
    R->>Db: Employees.FirstOrDefault(e => e.Id == user.EmployeeId)
    Db-->>R: Employee | null
    R-->>H: Employee?
```

It's used by the dashboard (to resolve the caller's scope), the
assignments "my" endpoint, and issue creation (to derive the
reporter). It's the reason `EmployeeRepository` is the odd one out
with a `UserManager` dependency.

## Related

- [`03-request-lifecycle.md`](./03-request-lifecycle.md) — the write path in detail
- [`04-domain-model.md`](./04-domain-model.md) — the entities being stored
- [`06-security-and-auth.md`](./06-security-and-auth.md) — the Identity side
- [`07-development-and-ci.md`](./07-development-and-ci.md) — running against the emulator
