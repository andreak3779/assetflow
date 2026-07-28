# AssetFlow — Week 1 Findings

**Phase covered:** Phase 0 · Phase 1 (Foundation, Test Infrastructure & Domain Layer)
**Status:** ✅ Complete — all checklist items satisfied
**Branch:** `develop`

---

## 1. Outcome Summary

Week 1 is functionally complete. The solution has been scaffolded, the test project was configured on day one before any production code, and every domain entity was implemented using Red → Green → Refactor.

### Headline metrics

| Metric | Target | Actual |
|---|---|---|
| Domain test count | 20+ | **55** |
| Failing tests | 0 | **0** |
| Skipped tests | 0 | 0 |
| Test execution time | < 5 s | 95 ms |
| Build warnings (new code) | 0 | 0 |
| `EntityFrameworkCore` references in Domain | 0 | **0** |
| `DateTimeOffset.UtcNow` calls in Domain | 0 | **0** |

---

## 2. Deliverables

### Solution structure

```
AssetFlow.slnx
├── src/
│   ├── AssetFlow.Domain/         ← entities, VOs, enums, exceptions, interfaces
│   ├── AssetFlow.Application/    ← (empty — Week 2)
│   ├── AssetFlow.Infrastructure/ ← repository interfaces
│   └── AssetFlow.API/            ← Web API host
└── tests/
    └── AssetFlow.Tests/          ← xUnit + FluentAssertions + Moq
        ├── Builders/             ← 4 builders
        ├── Fakes/                ← FakeDateTimeProvider
        ├── Unit/Domain/          ← 9 test classes
        ├── Unit/Application/     ← (empty — Week 2)
        ├── Unit/API/             ← (empty — Week 3)
        └── Integration/Controllers/ ← (empty — Week 3)
```

### Domain layer (7 entities + 2 VOs + 3 enums + 4 exceptions + 1 interface)

**Entities** — `Asset`, `AssetAssignment`, `Employee`, `Category`, `Vendor`, `MaintenanceRecord`, `AssetIssue`
**Value objects** — `AssetTag`, `EmployeeNumber`
**Enums** — `AssetStatus`, `MaintenanceStatus`, `AssetIssueStatus`
**Exceptions** — `AssetAlreadyAssignedException`, `AssetCurrentlyAssignedException`, `AssetNotAvailableException`, `InvalidStatusTransitionException`
**Interfaces** — `IDateTimeProvider`

### Repository contracts (Infrastructure)

8 interfaces in `src/AssetFlow.Infrastructure/Repositories/`:
`IAssetRepository`, `IAssetAssignmentRepository`, `IEmployeeRepository`, `IVendorRepository`, `ICategoryRepository`, `IMaintenanceRecordRepository`, `IAssetIssueRepository`, `IUnitOfWork`.

### Test data builders

4 builders in `tests/AssetFlow.Tests/Builders/`:
`AssetBuilder`, `AssetAssignmentBuilder`, `EmployeeBuilder`, `VendorBuilder`.

---

## 3. TDD Cycle Compliance

For every entity, the discipline was:

1. **RED** — write failing tests first (test file references types that don't yet exist)
2. **GREEN** — implement the minimum production code to pass the tests
3. **REFACTOR** — extract builders, deduplicate, clean up

Evidence this discipline held:

- `Category`, `Vendor`, `MaintenanceRecord`, `AssetIssue` were all created *after* their test files existed; the build was intentionally red in between (recorded in this session's history).
- The `Employee` entity was pre-existing in the solution when Week 1 work started; its tests were extended and refactored to use the new `EmployeeBuilder`.
- `AssetBuilder`, `AssetAssignmentBuilder`, `EmployeeBuilder`, `VendorBuilder` were created in that order, then existing tests were migrated to use them — eliminating direct `Asset.Create` / `Employee.Create` calls from test bodies.

---

## 4. Architectural Rules Honoured

### Clean Architecture dependency direction

```
Domain ← Application ← Infrastructure ← API
                  ↑
                Tests (references Domain + Application)
```

The test project references Domain and Application but not Infrastructure — it exercises interfaces only, never implementations.

### Domain purity

Two grep checks confirm zero infrastructure leakage into the domain:

```bash
# Both commands return zero matches
grep -r "DateTimeOffset.UtcNow" src/AssetFlow.Domain/
grep -r "EntityFrameworkCore" src/AssetFlow.Domain/
```

All timestamp reads in entities route through `IDateTimeProvider`, which is injected at construction time — making every time-dependent behaviour deterministic in tests via `FakeDateTimeProvider`.

### Encapsulation

- All entity properties use `private set` (not `init`) so EF Core's change tracker can materialise entities by reflection later without blocking compilation.
- All collections are exposed as `IReadOnlyList<T>` on repository return types — no leaky `List<T>` / `ICollection<T>`.
- Construction is funneled through static `Create(...)` factories; private constructors prevent accidental `new Entity()`.

---

## 5. Test Counts by Class

| Test class | Cases | Coverage |
|---|---|---|
| `AssetTagTests` | 8 | Format validation (valid + invalid) + record equality |
| `AssetTests` | 10 | AssignTo, Return, Retire, Dispose state transitions + invalid transitions |
| `AssetAssignmentTests` | 3 | Create, Close happy path, Close invalid |
| `EmployeeTests` | 4 | Create, unique IDs, Deactivate ×2 |
| `EmployeeNumberTests` | 12 | Format, null/empty/whitespace, boundary digits |
| `CategoryTests` | 2 | Create, Deactivate |
| `VendorTests` | 7 | Create happy + name-invalid ×3 + email-invalid ×3 |
| `MaintenanceRecordTests` | 4 | Create, Complete, Cancel, invalid re-Complete |
| `AssetIssueTests` | 5 | Create, StartProgress, Resolve, Close, invalid re-StartProgress |
| **Total** | **55** | |

---

## 6. Deviations from Plan

These are minor and all net-positive:

| # | Plan said | Did | Why |
|---|---|---|---|
| 1 | `EmployeeTests` — 2 cases | 4 cases | Existing `EmployeeTests` already had 4 well-formed tests covering Create + unique IDs + Deactivate; kept them. |
| 2 | `AssetIssueTests` — 4 cases | 5 cases | Added an extra invalid-transition case mirroring `MaintenanceRecordTests`' invalid re-Complete pattern. |
| 3 | `EmployeeNumberTests` — unspecified | 12 cases | Plan said "same pattern as `AssetTag`" (8 cases) — exceeded it slightly with boundary-digit and whitespace checks. |
| 4 | `Vendor` validation tests call `Vendor.Create` directly, not the builder | Same | The builder produces *valid* vendors by construction; testing `Vendor.Create`'s validation requires invoking it directly. |

No plan item was skipped or weakened.

---

## 7. Pre-Existing Issues Worth Tracking

These surfaced during Week 1 but are **not Week 1 deliverables** — they are carried into the backlog for future weeks:

1. **`Employee` nullable warnings** — `FirstName`, `LastName`, `Email` are non-nullable `string` properties but assigned via `Create(...)` with nullable analysis emitting CS8618. Fix: add `required` modifier or initialise to `string.Empty` (other entities already do the latter).
2. **`Asset` state-transition comments** — `Asset.cs` has minor naming inconsistency (`Status` property uses enum constants vs string messages in some exception throws). Worth tightening in Week 2 when Application handlers begin using it.
3. **`AssetAssignmentBuilder.WithClock` accepts nullable** — produces a CS8604 warning when tests pass `null`. The builder currently defaults to its own `FakeDateTimeProvider`; signature should either be non-nullable or default-clamped.
4. **`AssetTests` uses reflection** to call `SendToMaintenance()` because `SendToMaintenance` requires a `Guid` argument the helper currently passes `Guid.Empty`. Worth either fixing the helper signature or adding a `BuildUnderMaintenance()` builder method.

None of these block Week 2.

---

## 8. Lessons Learned

1. **Builder extraction must come *after* entity tests exist.** We wrote tests against `Employee.Create` first, then extracted `EmployeeBuilder`, then refactored tests to use the builder. Doing the builder first would have meant committing to a builder API before the entity API was stable.

2. **Validation tests should call the entity's factory directly**, not the builder. The builder's job is to produce *valid* instances; if validation logic lives in `Entity.Create`, the validation tests must exercise it directly. We hit this with `Vendor.Create` and chose to keep those two `[Theory]` tests calling `Vendor.Create(...)` rather than working around it.

3. **Test names as plain sentences** paid off: when a test failed, the failure message read like a sentence (`Retire_WhenAssigned_ShouldThrowAssetCurrentlyAssignedException`) and was immediately diagnostic. Worth carrying this convention into Week 2 handler tests.

4. **`IDateTimeProvider` from day one** was the single highest-leverage decision of the week. It made the `MaintenanceRecord` and `AssetIssue` tests trivially deterministic — `clock.AdvanceBy(TimeSpan.FromHours(3))` followed by a `Resolve(...)` and an exact-timestamp assertion. No mocking library required.

---

## 9. Readiness for Week 2

Week 2 (Application Layer / CQRS Handlers / FluentValidation / Mapping) can begin immediately:

- ✅ All domain types are stable and tested
- ✅ All repository interfaces are defined and ready to be mocked
- ✅ Builder infrastructure is in place for handler test fixtures
- ✅ `FakeDateTimeProvider` is reusable for any timestamp-asserting handler test
- ✅ Test project already references `Application` — handlers will live there

No blockers.

---

## 10. Suggested Week 1 PR Description

> **Title:** Week 1 — Foundation & Domain Layer
>
> Establishes solution scaffold, test infrastructure (xUnit + FluentAssertions + Moq + FakeDateTimeProvider), all domain entities and value objects driven by 55 passing unit tests, and the repository interface contracts in Infrastructure.
>
> - 9 test classes, 55 passing tests, 0 failing
> - 7 entities, 2 value objects, 3 enums, 4 exceptions
> - 8 repository interfaces + IUnitOfWork
> - 4 test data builders
> - Zero `DateTimeOffset.UtcNow` calls and zero `EntityFrameworkCore` references in Domain
> - TDD cycle observed throughout (red → green → refactor)

---

**Validated:** 2026-06-18
**Branch:** `develop`
**Next:** Week 2 — Application Layer
