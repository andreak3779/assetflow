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
