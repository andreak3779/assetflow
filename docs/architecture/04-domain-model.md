# 04 — Domain Model

> The nouns of AssetFlow, the rules they obey, and the state
> machines that encode the asset lifecycle.

## Layer rules

`AssetFlow.Domain` has **zero package references**. It doesn't know
EF Core, MediatR, or ASP.NET Core exist. It is plain C#.

Three consequences:

- **Entities are not POCOs.** Every entity has a `private`
  parameterless constructor for EF materialisation and a `private`
  or `static` real constructor. The only way to create one is a
  static factory that enforces its invariants.
- **Setters are `private`.** State changes go through named
  methods — `AssignTo`, `Return`, `Retire` — which validate before
  mutating.
- **The clock is injected.** Anything that needs "now" takes an
  `IDateTimeProvider`, so tests can advance time deterministically.

## Entity map

```mermaid
erDiagram
    Category ||--o{ Asset : "classifies"
    Vendor ||--o{ Asset : "supplies"
    Asset ||--o{ AssetAssignment : "has history"
    Employee ||--o{ AssetAssignment : "holds"
    Asset ||--o{ AssetIssue : "has"
    Employee ||--o{ AssetIssue : "reports"
    Asset ||--o{ MaintenanceRecord : "has"
    Department ||--o{ Employee : "employs"
    Employee ||--o{ Employee : "reports to"

    Asset {
        Guid Id PK
        AssetTag Tag UK
        string Name
        Guid CategoryId FK
        AssetStatus Status
        Guid? AssignedToEmployeeId
        Guid? VendorId
        string? SerialNumber
        DateOnly? WarrantyExpiry
    }
    AssetAssignment {
        Guid Id PK
        Guid AssetId FK
        Guid EmployeeId FK
        string AssignedByUserId
        DateTimeOffset AssignedAt
        DateTimeOffset? ReturnedAt
    }
    AssetIssue {
        Guid Id PK
        Guid AssetId FK
        Guid ReportedByEmployeeId FK
        AssetIssueStatus Status
        IssuePriority Priority
    }
    MaintenanceRecord {
        Guid Id PK
        Guid AssetId FK
        MaintenanceStatus Status
        MaintenanceType Type
        DateOnly ScheduledDate
    }
    Employee {
        Guid Id PK
        EmployeeNumber EmployeeNumber UK
        string FirstName
        string LastName
        Guid? DepartmentId FK
        Guid? ManagerId FK
        bool IsActive
    }
    Department {
        Guid Id PK
        string Name
        string Code
        Guid? ManagerId FK
    }
    Category {
        Guid Id PK
        string Name
        bool IsActive
    }
    Vendor {
        Guid Id PK
        string Name
        string ContactEmail
    }
```

Note `Employee.ManagerId` is a **self-reference** — the org chart
is one level deep in the data model, and "direct reports" is a
query, not a hierarchy traversal. There's no recursive CTE
because Cosmos doesn't do them well.

## The nine entities

| Entity | Purpose | Key fields |
|---|---|---|
| `Asset` | A physical asset | `Tag`, `Status`, `CategoryId`, `VendorId`, `AssignedToEmployeeId`, `WarrantyExpiry` |
| `AssetAssignment` | One holding of an asset by an employee | `AssetId`, `EmployeeId`, `AssignedAt`, `ReturnedAt` |
| `AssetIssue` | A problem reported against an asset | `AssetId`, `ReportedByEmployeeId`, `Priority`, `Status` |
| `MaintenanceRecord` | A maintenance job on an asset | `AssetId`, `Type`, `Status`, `ScheduledDate`, `Cost`, `VendorId` |
| `Employee` | A person | `EmployeeNumber`, `DepartmentId`, `ManagerId`, `IsActive` |
| `Department` | An org unit | `Name`, `Code`, `ManagerId` |
| `Category` | An asset classification | `Name`, `IsActive` |
| `Vendor` | A supplier | `Name`, `ContactEmail` |
| `AuditLog` | Append-only change record | `EntityName`, `EntityId`, `Action`, `Diff`, `UserId` |

## Value objects

Two, both with a single static factory and a `Value` property.

```mermaid
classDiagram
    class AssetTag {
        +string Value
        +static AssetTag Create(string raw)
        +bool IsValid(string raw)
    }
    class EmployeeNumber {
        +string Value
        +static EmployeeNumber Create(string raw)
        +bool IsValid(string raw)
    }
```

| Value object | Pattern | Notes |
|---|---|---|
| `AssetTag` | `^AST-\d{5}$` | e.g. `AST-00042` |
| `EmployeeNumber` | `^EMP-\d{5}$` | e.g. `EMP-00007` |

Both throw `ArgumentException` (→ HTTP 400) on invalid input, and
both are stored as an **embedded sub-document** in Cosmos rather
than a separate container.

> The plan specified `EMP-\d{4}`; the code uses `EMP-\d{5}`. The
> longer form won because it's what the seed data and tests use.
> The plan should be updated to match the code.

## The asset state machine

The heart of the domain. `Asset.Status` moves through five states,
and **every** transition is guarded.

```mermaid
stateDiagram-v2
    [*] --> Available : Asset.Create()

    Available --> Assigned : AssignTo(employeeId)
    Assigned --> Available : Return()

    Available --> UnderMaintenance : SendToMaintenance()
    UnderMaintenance --> Available : Return()

    Available --> Retired : Retire()
    Assigned --> Retired : Retire() (blocked)
    UnderMaintenance --> Retired : Retire() (blocked)

    Available --> Disposed : Dispose()
    UnderMaintenance --> Disposed : Dispose()
    Assigned --> Disposed : Dispose() (blocked)
```

### The guards

| Transition | Rule | Exception on violation |
|---|---|---|
| `AssignTo` | status must be `Available` | `AssetAlreadyAssignedException` / `AssetNotAvailableException` |
| `Return` | status must be `Assigned` or `UnderMaintenance` | `InvalidStatusTransitionException` |
| `SendToMaintenance` | must not be `Assigned` (close the assignment first) | `AssetNotAvailableException` |
| `Retire` | must not be `Assigned`, `UnderMaintenance` or `Disposed` | `AssetCurrentlyAssignedException` / `InvalidStatusTransitionException` |
| `Dispose` | must not be `Assigned`; `Disposed` is terminal | `AssetCurrentlyAssignedException` / `InvalidStatusTransitionException` |

### The one-active-assignment rule

An asset can be held by at most one employee at a time. This is
enforced **twice**, on purpose:

1. **In the domain** — `AssignTo` refuses a non-`Available` asset.
2. **In the assignment aggregate** — `AssetAssignment.IsActive` is
   `ReturnedAt == null`, and `Return` throws
   `AssignmentAlreadyReturnedException` if called twice.

There's also a **secondary guard on the asset itself**:
`Asset.AssignedToEmployeeId` is updated atomically by `AssignTo`
and cleared by `Return`. A handler can read the current holder
without querying the assignment repository.

`AssignAssetHandler` adds a third check — it looks for an existing
active assignment before calling `AssignTo`, so the error message
can be specific.

### A note on `Retire` from `Assigned`

Retiring an asset that's still in someone's hands is blocked. That
seems strict, but it's the honest reading: you can't retire
equipment somebody is using. The path is return → retire.

## Issue and maintenance lifecycles

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Open : Create()
    Open --> InProgress : Start()
    Open --> Resolved : Resolve()
    InProgress --> Resolved : Resolve()
    Resolved --> Closed : Close()
    Resolved --> InProgress : Reopen()
```

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Scheduled : Create()
    Scheduled --> InProgress : Start()
    Scheduled --> Cancelled : Cancel()
    InProgress --> Completed : Complete()
    InProgress --> Cancelled : Cancel()
    Completed --> [*]
    Cancelled --> [*]
```

`AssetIssue` tracks *who* resolved it (`ResolvedByUserId`) and
*when* (`ResolvedAt`, `ClosedAt`) — separate from the reporter,
because the two are different people in the normal case.

`MaintenanceRecord` carries `ScheduledDate` and `CompletedDate` as
`DateOnly` — a maintenance date is a calendar fact, not an instant.
`Asset.WarrantyExpiry` is `DateOnly` for the same reason.

## The seven enums

| Enum | Members | Where it matters |
|---|---|---|
| `AssetStatus` | Available, Assigned, UnderMaintenance, Retired, Disposed | the state machine |
| `AssetIssueStatus` | Open, InProgress, Resolved, Closed | the issue lifecycle |
| `MaintenanceStatus` | Scheduled, InProgress, Completed, Cancelled | the maintenance lifecycle |
| `MaintenanceType` | Repair, Upgrade, Inspection, Replacement | reporting |
| `IssuePriority` | Low, Medium, High, Critical | triage |
| `AuditAction` | Added, Modified, Removed | the audit trail |
| `UserRole` | Admin, Manager, Employee, Auditor | authorization |

All seven serialise as their **string name** on the wire
(`"High"`, not `2`) — see decision #5 in
[`08-decisions.md`](./08-decisions.md).

## Domain exceptions

All six derive from one abstract base, so a single `catch` clause
maps the whole hierarchy to 409 Conflict.

```mermaid
classDiagram
    Exception <|-- DomainException
    DomainException <|-- AssetAlreadyAssignedException
    DomainException <|-- AssetCurrentlyAssignedException
    DomainException <|-- AssetNotAvailableException
    DomainException <|-- AssignmentAlreadyReturnedException
    DomainException <|-- DuplicateAssetTagException
    DomainException <|-- InvalidStatusTransitionException
```

| Exception | Means |
|---|---|
| `AssetAlreadyAssignedException` | the asset is already assigned |
| `AssetCurrentlyAssignedException` | the operation needs the asset returned first |
| `AssetNotAvailableException` | the asset isn't in a state that permits this |
| `AssignmentAlreadyReturnedException` | the assignment was already closed |
| `DuplicateAssetTagException` | the asset tag is already taken |
| `InvalidStatusTransitionException` | the state machine forbids this move |

`DomainException` lives in the Domain layer; the API's exception
middleware maps it. That's the dependency running the right way.

## Audit trail

`AuditLog` is append-only and is **not** itself audited. It's
written by the `SaveChangesAsync` override, not by a handler — so
no change can slip past it by forgetting to call something.

| Field | Meaning |
|---|---|
| `EntityName` | CLR type name, e.g. `"Asset"` |
| `EntityId` | the entity's id, as a string |
| `Action` | Added / Modified / Removed |
| `Diff` | JSON — the changed properties for `Modified`, a full snapshot otherwise |
| `UserId` | from `IUserContext`; null for background jobs and seeds |
| `Timestamp` | from the clock |

JSON blobs are truncated to a maximum length so an individual
document stays well under the Cosmos 2 MB limit.

## Domain rules summary

1. **Entities are created by factories, never by `new`.** The
   factory validates; the constructor doesn't need to.
2. **State changes go through guarded methods.** No public setters.
3. **The clock is injected.** `IDateTimeProvider` is a Domain
   interface; Infrastructure provides `SystemDateTimeProvider`.
4. **One active assignment per asset.** Enforced in two places.
5. **Operator identity is server-derived.** The client never says
   who did what.
6. **The domain knows nothing about persistence.** No EF
   attributes, no `IQueryable`, no Cosmos concepts.

## Related

- [`02-architecture-overview.md`](./02-architecture-overview.md) — where the Domain layer sits
- [`03-request-lifecycle.md`](./03-request-lifecycle.md) — a handler calling into the domain
- [`05-data-architecture.md`](./05-data-architecture.md) — how these entities are stored
- [`06-security-and-auth.md`](./06-security-and-auth.md) — role-based scoping of this model
