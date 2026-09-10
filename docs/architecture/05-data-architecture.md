# 05 — Data Architecture

> **Stub.** Full content lands in commit 2.

## What this will contain

The runtime data topology: two contexts, two stores.

- **`AssetFlowDbContext`** (Cosmos) — domain entities + the
  `AuditLog`. Container names, partition keys, indexing
  policy notes. A table: container → partition key → owning
  entity.
- **`AssetFlowIdentityDbContext`** (SQLite) — Identity users,
  roles, claims, refresh tokens. Why SQLite: the Cosmos
  provider does not support `IdentityDbContext`. Why a
  separate context: cross-context FKs are not a thing in EF
  Core; the split makes the boundary explicit.

The audit-log flow: a Mermaid `flowchart` showing how
`SaveChangesAsync` walks the change tracker, builds a JSON
snapshot (Added/Removed) or a `{ property: { from, to } }`
diff (Modified), and writes one `AuditLog` row per change in
the same transaction. The `Timestamp` is stamped by the
change-tracker override; callers cannot lie.

The SQLite-fallback path: `CosmosDbContextFixture` probes
TCP `localhost:8081`; if unreachable, it creates a temp
SQLite file and runs the same `EnsureCreated` against it.
The integration tests run identically against either
backend, so the test path is the contract, not the
production path.

## Key tables (final list lands in commit 2)

| Container / table | Partition | Owning entity |
|---|---|---|
| `Assets` | `/id` | `Asset` |
| `AssetAssignments` | `/assetId` | `AssetAssignment` |
| `AssetIssues` | `/assetId` | `AssetIssue` |
| `MaintenanceRecords` | `/assetId` | `MaintenanceRecord` |
| `Categories` | `/id` | `Category` |
| `Departments` | `/id` | `Department` |
| `Employees` | `/id` | `Employee` |
| `Vendors` | `/id` | `Vendor` |
| `AuditLog` | `/EntityName` | `AuditLog` |
| `AssetFlow.Identity.db` (SQLite) | n/a | Identity rows |
