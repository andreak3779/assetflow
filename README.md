# AssetFlow

> 🚧 **Work in progress.** The back end is largely built. The front end covers login, the app shell,
> the dashboard and the asset list and detail; assignments, maintenance, issues, vendors and
> employees are still to come.

An asset management API + Angular front-end built with .NET 10, following Clean Architecture and Domain-Driven Design principles.

Tracks physical assets through their full lifecycle — **purchase → assign → return → maintain → retire** — along with the people side (employees, departments, managers) and the workflow side (issues, maintenance records, role-scoped dashboards).

## Architecture

```mermaid
graph TB
    Browser["👤 Angular 21 SPA<br/><i>login, shell, dashboard, assets</i>"]
    API["🏢 AssetFlow API<br/><i>.NET 10 · Clean Architecture</i>"]
    Cosmos[("🗄️ Cosmos DB Emulator<br/><i>9 domain containers</i>")]
    Identity[("🗄️ SQLite<br/><i>ASP.NET Core Identity</i>")]

    Browser -->|"/api/** · Bearer JWT"| API
    API -->|"EF Core Cosmos provider"| Cosmos
    API -->|"EF Core SQLite provider"| Identity

    classDef store fill:#e8eef7,stroke:#4a6fa5
    class Cosmos,Identity store
```

Four projects, one dependency direction: **`Domain` ← `Application` ← `Infrastructure` ← `API`**. `AssetFlow.Domain` has *zero* package references — it doesn't know EF Core exists.

📖 **Full architecture documentation: [`docs/architecture/`](./docs/architecture/README.md)** — 9 documents (00–08) with 33 Mermaid diagrams: [system overview](./docs/architecture/01-system-overview.md) · [architecture overview](./docs/architecture/02-architecture-overview.md) · [request lifecycle](./docs/architecture/03-request-lifecycle.md) · [domain model](./docs/architecture/04-domain-model.md) · [data architecture](./docs/architecture/05-data-architecture.md) · [security & auth](./docs/architecture/06-security-and-auth.md) · [decisions (ADRs)](./docs/architecture/08-decisions.md)

## Tech Stack

| Layer | Technology |
|---|---|
| ![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white) | Runtime & SDK |
| ![C#](https://img.shields.io/badge/C%23-14.0-239120?logo=csharp&logoColor=white) | Language |
| ![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?logo=dotnet&logoColor=white) | API host |
| ![Angular](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white) | Front-end (standalone components, signals) |
| ![Material](https://img.shields.io/badge/Angular_Material-21-7B1FA2?logo=angular&logoColor=white) | UI components |
| ![MediatR](https://img.shields.io/badge/MediatR-14-8A2BE2) | Command/query dispatch |
| ![FluentValidation](https://img.shields.io/badge/FluentValidation-12-4B7BEC) | Input validation |
| ![xUnit](https://img.shields.io/badge/xUnit-Tests-512BD4?logo=dotnet&logoColor=white) | Test framework |
| ![FluentAssertions](https://img.shields.io/badge/FluentAssertions-Assertions-5096F0) | Test assertions |
| ![EF Core](https://img.shields.io/badge/EntityFrameworkCore-10.0-512BD4?logo=dotnet&logoColor=white) | ORM |
| ![Azure Cosmos DB](https://img.shields.io/badge/Cosmos_DB-Emulator-0078D4?logo=microsoftazure&logoColor=white) | Persistence (Azure Cosmos DB Emulator in Docker — local dev only; no production deploy) |

## Project Structure

```
AssetFlow/
├── src/
│   ├── AssetFlow.Domain          # Entities, value objects, enums, domain exceptions
│   ├── AssetFlow.Application     # Commands, queries, handlers, validators, DTOs, abstractions
│   ├── AssetFlow.Infrastructure  # EF Core, repositories, Identity/JWT, Cosmos bootstrap
│   └── AssetFlow.API             # ASP.NET Core Web API — 11 controllers
├── tests/
│   └── AssetFlow.Tests           # 417 unit + integration tests
├── assetflow-ui/                 # Angular 21 frontend — core/, shared/, features/
├── docs/
│   ├── architecture/             # The architect-onboarding read (9 docs, 33 diagrams)
│   └── AssetFlow_STATUS.md       # Per-phase progress + prioritised backlog
├── scripts/                      # cosmos-up.sh / cosmos-up.ps1 / cosmos-down.*
├── docker-compose.yml            # Cosmos DB Emulator (vnext-latest)
└── AssetFlow.slnx                # Solution
```

## API surface

11 controllers, 28 endpoints. The OpenAPI spec is served at `/openapi/v1.json` in Development; `src/AssetFlow.API/AssetFlow.API.http` has ready-to-run requests for every one.

| Area | Endpoints | Min. role |
|---|---|---|
| **Auth** | `POST /api/auth/login`, `POST /api/auth/refresh` | anonymous |
| **Assets** | `GET /api/assets`, `GET /api/assets/{id}` | authenticated |
| | `POST /api/assets`, `PUT /api/assets/{id}` | Admin |
| | `POST /api/assets/{id}/assign`, `/return` | Manager |
| **Assignments** | `GET /api/assignments/my` | authenticated |
| | `GET /api/assignments/team/{managerId}` | Manager of own team |
| | `GET /api/assignments` | Admin, Auditor |
| **Dashboard** | `GET /api/dashboard/summary` | authenticated (role-scoped) |
| **Reports** | `GET /api/reports/assets-by-status` | Admin, Auditor |
| | `GET /api/reports/warranty-expiring` | Admin, Auditor |
| | `GET /api/reports/assignments-by-department` | Admin, Auditor |
| **Issues** | `GET /api/issues`, `POST /api/issues` | authenticated |
| | `POST /api/issues/{id}/status` | Manager |
| **Maintenance** | `POST /api/maintenance`, `PUT /api/maintenance/{id}` | Admin |
| | `POST /api/maintenance/{id}/complete` | Admin |
| **Vendors** | `GET /api/vendors` | authenticated |
| | `POST /api/vendors`, `PUT /api/vendors/{id}` | Admin |
| **Employees** | `GET /api/employees` | authenticated |
| | `POST /api/employees` | Admin |
| **Lookups** | `GET /api/categories`, `/departments` | authenticated |

## Domain rules

The lifecycle is enforced in the Domain layer, not the UI:

```mermaid
stateDiagram-v2
    [*] --> Available
    Available --> Assigned : AssignTo()
    Assigned --> Available : Return()
    Available --> UnderMaintenance : SendToMaintenance()
    UnderMaintenance --> Available : Return()
    Available --> Retired : Retire()
    Available --> Disposed : Dispose()
```

- **One active assignment per asset** — enforced in the domain *and* in the assignment aggregate.
- **An assigned asset can't be sent to maintenance, retired, or disposed** — it must be returned first.
- **Every state change writes an audit row** — an append-only `AuditLog`, captured by a `SaveChangesAsync` override, not by hand.
- **The operator is never client-supplied** — handlers resolve the acting user from the JWT, so no request can be attributed to the wrong person.


## Local Runtime

AssetFlow runs locally only — it is a portfolio sample and is **not deployed to production**. The only infrastructure dependency is the **Azure Cosmos DB Emulator** running in a Docker container.

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- A container runtime with a Compose engine: either [Docker](https://www.docker.com/) (Docker Desktop ships `docker compose`) or [Podman Desktop](https://podman-desktop.io/) (enable the Compose engine under Settings → Resources → Compose → Setup; requires Podman 4.7+). The `cosmos-up` / `cosmos-down` scripts auto-detect `docker compose` first, then fall back to `podman compose`.
- *(Optional for the UI)* [Node.js 20+](https://nodejs.org/)

### Start the database

```bash
# Linux / macOS / WSL — works with Docker OR Podman Desktop
./scripts/cosmos-up.sh

# Windows (PowerShell)
pwsh ./scripts/cosmos-up.ps1
```

The script pulls `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-latest`, starts the container (via `docker compose` or `podman compose`), and waits for the readiness probe at `http://localhost:8080/ready`. Once ready:

- **SQL API gateway:** `https://localhost:8081/`
- **Data Explorer (web UI):** `http://localhost:1234/`
- **Health probe:** `http://localhost:8080/ready`
- **Well-known account key** (committed to `appsettings.json` — safe because it only works against `localhost`): `C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==`

To wipe state and start clean: `./scripts/cosmos-up.sh --recreate` (or `-Recreate` on PowerShell).

To stop the container (keeping the data volume): `./scripts/cosmos-down.sh`. Add `--purge` to also delete the volume.

### Run the API

```bash
dotnet run --project src/AssetFlow.API
```

The connection string in committed `appsettings.json` already points at the emulator and disables server-cert validation (dev only). The API ships 11 controllers; `curl http://localhost:5273/api/assets` returns a JSON payload (401 without a bearer token).

### Run the frontend

```bash
cd assetflow-ui
npm ci
npm start
```

The Angular dev server runs on `http://localhost:4200` and proxies `/api` to the backend on port 5273 (`assetflow-ui/proxy.conf.json`).

The front-end currently covers **login, the app shell, the dashboard, and the asset list + detail**. Five more feature areas (assignments, maintenance, issues, vendors, employees) and the asset write-path dialogs are still to come — see [`docs/AssetFlow_STATUS.md`](./docs/AssetFlow_STATUS.md) for the backlog.

### Sign in

In Development the API seeds four users on first boot, each linked to a seeded `Employee` row. The password is the same for all of them:

| Role | Email |
|---|---|
| Admin | `alice.anderson@assetflow.example.com` |
| Manager | `bob.brown@assetflow.example.com` |
| Employee | `carlos.cruz@assetflow.example.com` |
| Auditor | `diana.diaz@assetflow.example.com` |

Password: `AssetFlow-Dev-Password-2026!`

> **Development values only.** These accounts are seeded only in the `Development` and `Testing`
> environments; the seed is skipped everywhere else. The `Jwt:SigningKey` in `appsettings*.json` and
> this password are local demo values, and the Cosmos DB `AccountKey` is Microsoft's published
> emulator key. Any real deployment must supply its own signing key through configuration (for
> example `dotnet user-secrets set "Jwt:SigningKey" "<32+ random characters>"` or the
> `Jwt__SigningKey` environment variable) and must not use the seeded accounts.

The role decides the dashboard scope (`all` / `team` / `self`), which is why the users are linked to `Employee` rows — an account without that link resolves to scope `unknown`.

The three org-wide reports (assets by status, warranty expiring, assignments by department) are **Admin/Auditor only**. The dashboard hides those widgets for other roles rather than firing requests that would 403.

### Run the tests

```bash
dotnet test
cd assetflow-ui && npm test
```

The backend integration test fixture (P0.0.8) runs against the SQLite fallback by default; it probes for a reachable Cosmos emulator and uses it when one is running.

## Key design decisions

Condensed from [`docs/architecture/08-decisions.md`](./docs/architecture/08-decisions.md):

| Decision | Why |
|---|---|
| **Cosmos DB Emulator over SQL Server/Postgres** | Demonstrates a non-relational store; runs locally with no Azure subscription. Trade-off: no `GROUP BY` across partitions — worked around with per-key `Count` fan-outs. |
| **Identity split (Cosmos + SQLite)** | The Cosmos provider can't model ASP.NET Core Identity's schema — its `ConcurrencyStamp` is rejected as a concurrency token. |
| **Hand-rolled test fakes over Moq** | The assertion is "this handler called `SaveChangesAsync` exactly once," which reads more directly with a fake. |
| **RFC 9110 409 over 422 for state violations** | 422 is for syntactically valid but semantically incorrect *request content*; "can't assign a retired asset" is a conflict with current state. |
| **`JsonStringEnumConverter` globally** | Enums travel as `"High"`, not `2` — so an enum reorder can't silently break clients. |
| **`RequireUserId()` throws on anonymous** | If `[Authorize]` guarantees a principal, a null user id is a wiring bug, not a feature. The throw surfaces it. |
| **Manual `workflow_dispatch` CI over auto-on-PR** | There's no deploy target; a half-safety net is worse than a documented ritual. |

## Branching Strategy

- `main` — protected; the branch PRs target
- `develop` — integration branch
- `feature/phase-N-*` / `fix/*` — short-lived branches

`main` requires one approving review before merge.

## Status

See [`docs/AssetFlow_STATUS.md`](./docs/AssetFlow_STATUS.md) for the phase-by-phase breakdown, the prioritised backlog, and the known-bugs log.

| Area | State |
|---|---|
| Domain + Application + Infrastructure + API | ✅ complete — 417 tests green |
| Angular front-end | 🟡 ~55% — 4 of 9 feature areas; 41 Jest specs |
| Architecture docs | ✅ complete — 9 docs, 33 diagrams |
| CI/CD | ❌ not started — no `.github/workflows/` yet |
| Production deploy | ❌ out of scope by design |

## License

[MIT](LICENSE)
