# 07 — Development and CI

The build-and-test commands, the test conventions, the
branch strategy, and the (intentionally) manual CI/CD
posture.

**Build + test:**

```bash
dotnet build AssetFlow.slnx
dotnet test  AssetFlow.slnx --nologo
cd assetflow-ui && npm ci && npm test && npm run build
```

**Conventions:**

- Hand-rolled fakes (`FakeUnitOfWork`, `FakeDateTimeProvider`)
  over Moq. The test fixture asserts
  `_uow.SaveChangesCallCount` is `0` on failure paths and
  `1` on success — the assertion is the test, not the
  exception.
- `FakeDateTimeProvider` defaults to a fixed timestamp;
  expired-token tests advance the clock by 15-min lifetime
  + 1-min `ClockSkew` + 1-min margin (17 min total).
- `WebApplicationFactory<Program>` boots the API in-process
  with the same `CosmosDbContextFixture` the unit tests use;
  the suite runs identically against Cosmos or SQLite.

**Branch strategy:**

- `main` is the only active branch and the only protected
  branch. Features ship as commits on `main`.
- There is no integration branch. A `develop` branch
  exists in the repository's history but is a stale,
  diverged early-phase branch — it is not an ancestor of
  `main` and nothing merges into it.
- Every commit on `main` is a green test suite — no
  `WIP:` commits, no broken intermediates.

**CI/CD posture (deliberate):**

- Both CI and CD are `workflow_dispatch` only — no
  `pull_request` or `push` triggers.
- CI runs the full `dotnet test` + Angular build on demand.
- CD is build-only (no `azure/webapps-deploy`) because the
  project decision is **no production deploy**.
- The manual discipline is documented in the README so
  collaborators (and future-you) don't skip it.
