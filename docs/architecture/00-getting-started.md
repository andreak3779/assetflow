# Getting Started

> Goal: in 10 commands, take a fresh clone to a running API + a
> green test suite. Every step has a "How do I know it worked?"
> check.

**Audience:** first-time contributor, or anyone who wants the
shortest path to a running stack. The
[system overview](./01-system-overview.md) explains what you're
about to run; this doc explains *how* to run it.

## 0. Prerequisites (one-time)

| Tool | Minimum | Why |
|---|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/) | 10.0.x | Builds the back-end. |
| [Docker](https://www.docker.com/) or [Podman 4.7+](https://podman-desktop.io/) | any recent | Runs the Cosmos DB Emulator. |
| *(optional)* [Node.js](https://nodejs.org/) | 20 LTS | Builds the Angular front-end (P5; not required for the back-end). |
| Bash or PowerShell | any | The `cosmos-up` / `cosmos-down` scripts ship in both. |

Verify:

```bash
dotnet --version       # 10.x
docker --version       # any recent
node --version         # v20+ (optional)
```

## 1. Clone the repo

```bash
git clone https://github.com/andreak3779/assetflow.git
cd assetflow
```

**How do I know it worked?** You see the project layout (`src/`,
`tests/`, `assetflow-ui/`, `docs/`, `scripts/`, `docker-compose.yml`).

## 2. Start the Cosmos DB Emulator

```bash
# Linux / macOS / WSL
./scripts/cosmos-up.sh

# Windows (PowerShell)
pwsh ./scripts/cosmos-up.ps1
```

The script:

1. Pulls `mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-latest`
   (≈ 1 GB first time).
2. Starts the container via `docker compose` (falls back to
   `podman compose`).
3. Waits up to 5 minutes for the readiness probe at
   `http://localhost:8080/ready`.

**How do I know it worked?** The script prints
`Cosmos DB Emulator is ready.` with the gateway URL
(`https://localhost:8081/`), Data Explorer URL
(`http://localhost:1234/`), and the well-known account key.

> **Production note.** The well-known emulator key is committed to
> `appsettings.json` because it only works against `localhost`.
> Any non-localhost endpoint is a misconfiguration; this is by
> design.

## 3. Build the back-end

```bash
dotnet build AssetFlow.slnx
```

**How do I know it worked?** Last line of output is
`Build succeeded. 0 Warning(s) 0 Error(s)` (one
`CS0618` warning from `CosmosBootstrapper.cs` is pre-existing and
unrelated to your build).

## 4. Run the test suite

```bash
dotnet test AssetFlow.slnx --nologo
```

**How do I know it worked?** Last line is
`Passed! - Failed: 0, Passed: 389, Skipped: 4, Total: 393`.
The 4 skips are documented as intentional (e.g.
`SeedDataHostedService` production-environment test).

> **What if the Cosmos emulator isn't running?** The integration
> tests auto-detect: the `CosmosDbContextFixture` probes TCP
> `localhost:8081`, and if unreachable, falls back to a SQLite
> temp file. The full suite still runs green either way.

## 5. Run the API

```bash
dotnet run --project src/AssetFlow.API
```

Wait for the line `Now listening on: http://localhost:5273`.

**How do I know it worked?** From a second terminal:

```bash
# Anonymous reads return 401 (the API has [Authorize] on every
# controller; the auth gate is real).
curl -i http://localhost:5273/api/categories
# HTTP/1.1 401 Unauthorized
```

If you see 401, the API is alive and the auth gate is doing its
job. To exercise an authenticated request, the integration tests
in `tests/AssetFlow.Tests/Integration/Api/AuthControllerIntegrationTests.cs`
show the flow; the short version is:

```bash
# 1. Seed a user (tests do this; the API has no user-seed endpoint
#    because the project decision was to bootstrap users in tests
#    rather than ship a default admin). Easiest path: run the test
#    suite — TestAuthHelper creates an admin, logs in, and you can
#    then issue tokens yourself.
# 2. POST /api/auth/login with the seeded email + password
# 3. Send the returned access_token as a Bearer on /api/* calls
```

For a fuller walkthrough of the auth flow, see
[`06-security-and-auth.md`](./06-security-and-auth.md).

## 6. (Optional) Run the Angular front-end

```bash
cd assetflow-ui
npm ci
npm start
```

Dev server at `http://localhost:4200`. The API base URL defaults
to `http://localhost:5273` (see `src/environments/environment.ts`).

**How do I know it worked?** Browser shows the AssetFlow header
with the role-filtered navigation. The login form posts to
`/api/auth/login` against the running API.

> **Heads-up:** the front-end is currently at the P4-foundation
> milestone — DTO mirrors, role helpers, design docs, and
> red-phase spec stubs. Real components (login, shell, dashboard,
> assets) land in P5. The header renders; everything else is
> placeholder.

## 7. Tear down

```bash
# Stop the API: Ctrl-C in its terminal.

# Stop the Cosmos container (keeps the data volume):
./scripts/cosmos-down.sh

# Wipe the data volume and start fresh next time:
./scripts/cosmos-down.sh --purge
```

## What now?

- Read the [system overview](./01-system-overview.md) to
  understand the moving parts.
- Skim the [architecture overview](./02-architecture-overview.md)
  to learn the layering rules.
- Read the [decisions log](./08-decisions.md) to learn why each
  choice was made — saves you re-litigating it.
