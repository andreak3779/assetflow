# AssetFlow

> 🚧 **In Development**

An asset management API built with .NET 10, following Clean Architecture and Domain-Driven Design principles.

## Tech Stack

| Layer | Technology |
|---|---|
| ![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white) | Runtime & SDK |
| ![C#](https://img.shields.io/badge/C%23-14.0-239120?logo=csharp&logoColor=white) | Language |
| ![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?logo=dotnet&logoColor=white) | API host |
| ![xUnit](https://img.shields.io/badge/xUnit-Tests-512BD4?logo=dotnet&logoColor=white) | Test framework |
| ![Moq](https://img.shields.io/badge/Moq-Mocking-8AC149) | Mocking |
| ![FluentAssertions](https://img.shields.io/badge/FluentAssertions-Assertions-5096F0) | Test assertions |
| ![EF Core](https://img.shields.io/badge/EntityFrameworkCore-10.0-512BD4?logo=dotnet&logoColor=white) | ORM |
| ![Azure Cosmos DB](https://img.shields.io/badge/Cosmos_DB-Emulator-0078D4?logo=microsoftazure&logoColor=white) | Persistence (Azure Cosmos DB Emulator in Docker — local dev only; no production deploy) |

## Project Structure

```
AssetFlow/
├── src/
│   ├── AssetFlow.Domain          # Entities, value objects, domain events
│   ├── AssetFlow.Application     # Use cases, handlers, interfaces
│   ├── AssetFlow.Infrastructure  # EF Core, external services
│   └── AssetFlow.API             # ASP.NET Core Web API
├── tests/
│   └── AssetFlow.Tests           # Unit + Integration tests
├── assetflow-ui/                 # Angular frontend (Phase 5 — skeleton only)
├── scripts/                      # cosmos-up.sh / cosmos-up.ps1 / cosmos-down.*
├── docker-compose.yml            # Cosmos DB Emulator (vnext-latest)
└── docs/                         # Project plan + status + per-week notes
```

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

### Sign in

In Development the API seeds four users on first boot, each linked to a seeded `Employee` row. The password is the same for all of them:

| Role | Email |
|---|---|
| Admin | `alice.anderson@assetflow.example.com` |
| Manager | `bob.brown@assetflow.example.com` |
| Employee | `carlos.cruz@assetflow.example.com` |
| Auditor | `diana.diaz@assetflow.example.com` |

Password: `AssetFlow-Dev-Password-2026!`

The role decides the dashboard scope (`all` / `team` / `self`), which is why the users are linked to `Employee` rows — an account without that link resolves to scope `unknown`.

### Run the tests

```bash
dotnet test
cd assetflow-ui && npm test
```

The backend integration test fixture (P0.0.8) runs against the SQLite fallback by default; it probes for a reachable Cosmos emulator and uses it when one is running.

## Branching Strategy

- `main` — protected, production-ready
- `develop` — integration branch
- `feature/phase-N-*` — short-lived feature branches

## License

[MIT](LICENSE)
