# 04 — Domain Model

> **Stub.** Full content lands in commit 2.

## What this will contain

Entity-relationship diagram of the eight domain entities
(`Asset`, `AssetAssignment`, `AssetIssue`, `Category`,
`Department`, `Employee`, `MaintenanceRecord`, `Vendor`) plus
the two cross-context entities (`ApplicationUser` and
`ApplicationRole` on the SQLite side, `AuditLog` on the
Cosmos side). Cardinalities and required-vs-optional FK
relationships.

State-machine diagrams for the four entities with a
lifecycle:

- **Asset:** `Available` → `Assigned` → `Available` (return)
  → `UnderMaintenance` → `Available` (complete maintenance) /
  → `Retired` / → `Disposed`.
- **AssetAssignment:** open → closed (via `Return`).
- **AssetIssue:** `Open` → `InProgress` → `Resolved` → `Closed`.
- **MaintenanceRecord:** `Scheduled` → `InProgress` → `Completed`
  / `Cancelled` (the plan audit found `Cancelled` is not
  reachable from `InProgress`; this is documented and not a
  bug — the cancellation flow is restricted to pre-start).

The key invariants called out as numbered notes (each cross-
referenced from the relevant handler test):

1. An asset cannot be assigned while `UnderMaintenance`.
2. An issue cannot be `Resolved` without resolution notes.
3. A closed maintenance record cannot be re-edited.
4. `AssetAssignment.Return` is idempotent at the DB layer but
   the domain throws on second call (the throw surfaces 409).
