# AssetFlow UI

Angular 21 frontend for AssetFlow. Talks to the .NET 10 backend at
`http://localhost:5273` by default.

> Architecture and contract docs:
> - `docs/AssetFlow_P4_Angular_Plan.md` — overall P4 plan
> - `docs/AssetFlow_P4_Shell_Design.md` — app shell layout + nav
> - `docs/AssetFlow_P4_Assets_Design.md` — assets feature spec

## Prerequisites

- Node 20 LTS or later (`node --version`)
- npm 11+ (`npm --version`)
- The AssetFlow API running locally (see the repo root README for `cosmos-up.sh` + `dotnet run`)

## Install

```bash
npm ci
```

## Run

```bash
npm start
```

The dev server listens on `http://localhost:4200`. It proxies API
requests to `http://localhost:5273` via the dev-server proxy (see
`proxy.conf.json` once D1 lands).

## Test

```bash
npm test                 # one-shot
npm run test:watch       # watch mode
```

Specs use Jest 30 via `jest-preset-angular`. Coverage report lands in
`./coverage/`.

## Build

```bash
npm run build            # production bundle to dist/assetflow-ui/
```

## Environment

The API base URL is read from `src/environments/environment.ts`:

```typescript
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5273',
};
```

For a different backend, edit this file (or override at build time via
the `--configuration` flag once a production env is added).

## Folder layout

The tree below is the **planned** target. Items marked `(planned)`
don't exist on disk yet; items marked `spec` are red-phase TDD stubs
(co-located with the implementation they describe) that exist to pin
behaviour before the implementation lands.

```
src/app/
├── app.config.ts            # bootstrap providers
├── app.routes.ts            # top-level routes
├── app.ts                   # root component
├── core/                    # singleton services + app-wide concerns
│   ├── api/types.ts         # backend DTO mirrors (hand-maintained)
│   ├── auth/                # AuthService, JwtInterceptor, guards
│   └── error/               # ErrorInterceptor, ErrorService
├── store/                   # NgRx feature stores (auth, assets, dashboard)
├── shared/                  # presentational components, pipes, models
└── features/                # route-level feature modules
    ├── auth/login
    ├── shell/
    ├── dashboard/
    └── assets/
```

The same structure, as a Mermaid diagram (renders on GitHub, in
VS Code's Markdown preview, and in any tool that speaks Mermaid):

```mermaid
---
title: AssetFlow UI folder layout
---
flowchart TB
    SrcApp["src/app/"]:::root
    SrcApp --> AppConfig["app.config.ts<br/>bootstrap providers"]:::impl
    SrcApp --> AppRoutes["app.routes.ts<br/>top-level routes"]:::impl
    SrcApp --> AppTs["app.ts<br/>root component"]:::impl
    SrcApp --> Core["core/"]:::dir
    subgraph CoreSub [" "]
        direction TB
        CoreApiTypes["api/types.ts<br/>backend DTO mirrors"]:::impl
        CoreAuth["auth/"]:::dir
        subgraph CoreAuthSub [" "]
            direction TB
            AuthService["auth.service.ts (planned)"]:::planned
            AuthInterceptor["auth.interceptor.ts (planned)"]:::planned
            AuthGuard["auth.guard.ts (planned)"]:::planned
            AuthSpecs[".spec.ts stubs (red phase)"]:::spec
        end
        CoreError["error/"]:::dir
        subgraph CoreErrorSub [" "]
            direction TB
            ErrInterceptor["error.interceptor.ts (planned)"]:::planned
            ErrService["error.service.ts (planned)"]:::planned
        end
    end
    Core --> CoreApiTypes
    Core --> CoreAuth
    Core --> CoreError
    SrcApp --> Features["features/"]:::dir
    subgraph FeaturesSub [" "]
        direction TB
        FeatAuth["auth/login (planned)"]:::planned
        FeatShell["shell (planned)"]:::planned
        FeatDashboard["dashboard/"]:::dir
        FeatDashboard --> DashSpec["dashboard.component.spec.ts (red phase)"]:::spec
        FeatAssets["assets (planned)"]:::planned
    end
    Features --> FeatAuth
    Features --> FeatShell
    Features --> FeatDashboard
    Features --> FeatAssets
    SrcApp --> Shared["shared/"]:::dir
    subgraph SharedSub [" "]
        direction TB
        SharedRole["models/role.ts<br/>Role hierarchy helpers"]:::impl
    end
    Shared --> SharedRole
    SrcApp -.-> Store["store/<br/>NgRx feature stores (planned, not on disk)"]:::planned
    subgraph Legend [" "]
        direction LR
        L1["implemented (on disk)"]:::impl
        L2["spec stub (red phase TDD)"]:::spec
        L3["planned, not on disk"]:::planned
    end
    classDef root fill:#1f2937,color:#fff,stroke:#0b1220,stroke-width:2px
    classDef dir fill:#e0e7ff,color:#1e1b4b,stroke:#6366f1,stroke-width:1px
    classDef impl fill:#d1fae5,color:#065f46,stroke:#10b981,stroke-width:1px
    classDef spec fill:#fef3c7,color:#78350f,stroke:#f59e0b,stroke-width:1px
    classDef planned fill:#f3f4f6,color:#6b7280,stroke:#9ca3af,stroke-dasharray: 4 3
```

## Conventions

- **Spec-first:** every component / service / effect has a `*.spec.ts`
  co-located with the implementation. Specs run via Jest, not Karma.
- **`data-testid`** on every meaningful interactive element. Stable
  selectors — don't rely on CSS classes for tests.
- **Reactive forms** (not template-driven).
- **Standalone components** (no NgModule scaffolding).
- **Functional interceptors** (`withInterceptors([...])`).

## Common tasks

```bash
# Generate a new component (with spec)
npx ng generate component features/foo/foo --skip-tests=false

# Generate a new service
npx ng generate service core/foo/foo

# Lint
npx ng lint

# Type-check without building
npx tsc --noEmit
```
