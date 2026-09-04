# AssetFlow — Pass D Plan (P4 Angular foundation)

> Architecture + specs for the Angular frontend. The user writes the
> code; this document is the contract the code must satisfy.
>
> Companion to `AssetFlow_Week_4_Angular_Core_Assets.md` (the existing
> day-by-day rhythm) and the backend `AssetFlow_API.http` (the wire
> contract). Pass D = the four P4 sub-tasks P4.1 → P4.7 from
> `AssetFlow_STATUS.md`.

## Source-of-truth references

- `docs/AssetFlow_STATUS.md` — Phase 4 (backend) is done at ~85%; P3 reporting endpoints all wired
- `src/AssetFlow.API/AssetFlow.API.http` — every endpoint shape the UI consumes
- `src/AssetFlow.Application/Dtos/*` — backend DTOs the UI mirrors as TypeScript types
- `docs/AssetFlow_Week_4_Angular_Core_Assets.md` — daily rhythm (this plan extends, doesn't replace)

## Locked decisions

| Question | Decision | Why |
|---|---|---|
| UI library | Angular Material 21 (already in `package.json`) | Already installed; CDK gives us overlays / a11y for free |
| Charts | `chart.js` + `ng2-charts` (already installed) | Matches the plan; Angular wrapper avoids direct canvas manipulation |
| State | NgRx 21 (`@ngrx/store`) feature stores per domain | Already installed; matches the long-term Angular vision in the plan |
| Routing | Standalone APIs + `loadComponent` / `loadChildren` | Angular 21 default; no NgModule scaffolding |
| HTTP | `provideHttpClient(withInterceptors([...]))` | Functional interceptors replace the legacy class-based pattern |
| Testing | Jest 30 (already installed via `jest-preset-angular`) | Faster than Karma; matches the Week_4 rhythm doc |
| Reactive forms | `@angular/forms` reactive (not template-driven) | Type-safe; matches what we use elsewhere |
| CSS | SCSS per-component (no Tailwind, no CSS-in-JS) | Matches the existing `styles.scss` and per-component style files |
| Date handling | `Intl.DateTimeFormat` (native), no `date-fns` / `dayjs` until needed | YAGNI; native covers the dashboard's `WarrantyExpiry` table |

## Folder structure

```
assetflow-ui/src/app/
├── app.config.ts              # bootstrap providers (HTTP, router, store, interceptors, animations)
├── app.routes.ts              # top-level routes with role guards
├── app.ts                     # root component: <app-shell><router-outlet /></app-shell>
│
├── core/                      # singleton services + app-wide concerns
│   ├── api/
│   │   ├── types.ts           # mirrors of every backend DTO (strict, readonly)
│   │   └── api.service.ts     # thin HttpClient wrapper per resource (assets, auth, reports, ...)
│   ├── auth/
│   │   ├── auth.service.ts    # login/refresh/logout + currentUser$ signal
│   │   ├── auth.interceptor.ts# attaches Bearer token, refreshes on 401
│   │   ├── auth.guard.ts      # canActivate: requires authenticated
│   │   └── role.guard.ts      # canActivate: requires role(s)
│   ├── error/
│   │   ├── error.interceptor.ts  # maps ApiError -> user-facing messages
│   │   └── error.service.ts      # global snackbar driver
│   └── ui/
│       └── confirm-dialog.component.ts  # mat-dialog wrapper for destructive actions
│
├── store/                     # one folder per NgRx feature store
│   ├── auth/
│   │   ├── auth.actions.ts
│   │   ├── auth.reducer.ts
│   │   ├── auth.selectors.ts
│   │   └── auth.effects.ts
│   ├── assets/
│   │   ├── assets.actions.ts
│   │   ├── assets.reducer.ts
│   │   ├── assets.selectors.ts
│   │   └── assets.effects.ts
│   └── dashboard/
│       ├── dashboard.actions.ts
│       ├── dashboard.reducer.ts
│       ├── dashboard.selectors.ts
│       └── dashboard.effects.ts
│
├── shared/                    # presentational components, pure pipes, shared types
│   ├── components/
│   │   ├── status-chip.component.ts   # color-coded AssetStatus / IssueStatus chip
│   │   └── empty-state.component.ts   # "no data" with optional CTA
│   ├── pipes/
│   │   └── relative-date.pipe.ts      # "in 12 days" / "3 days ago"
│   └── models/
│       └── role.ts            # `type Role = 'Admin' | 'Manager' | 'Employee' | 'Auditor'`
│
└── features/                  # route-level feature modules
    ├── auth/
    │   └── login.component.ts
    ├── shell/
    │   └── shell.component.ts # mat-toolbar + mat-sidenav + role-filtered nav
    ├── dashboard/
    │   └── dashboard.component.ts
    └── assets/
        ├── asset-list.component.ts
        ├── asset-detail.component.ts
        └── asset-form-dialog.component.ts  # create + edit
```

## Routing (canonical)

```typescript
// app.routes.ts
export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent) },
  {
    path: '',
    loadComponent: () => import('./features/shell/shell.component').then(m => m.ShellComponent),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard',
        loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent) },
      { path: 'assets',
        loadComponent: () => import('./features/assets/asset-list.component').then(m => m.AssetListComponent) },
      { path: 'assets/:id',
        loadComponent: () => import('./features/assets/asset-detail.component').then(m => m.AssetDetailComponent) },
    ],
  },
  { path: '**', redirectTo: '' },
];
```

## Auth flow

```
[Browser boots] --> AuthService.init() reads tokens from sessionStorage
                 --> If access token present + not expired, populate currentUser$
                 --> Router navigates to '/' (shell guard runs)
                 --> If no token, guard redirects to /login

[Login submit]  --> POST /api/auth/login (email, password)
                 --> Save access + refresh tokens to sessionStorage
                 --> Store user (id, email, roles) in NgRx + a currentUser$ signal
                 --> Router redirects to '/dashboard'

[Authenticated request] --> JwtInterceptor attaches 'Authorization: Bearer <access>'
                        --> 200 OK proceeds
                        --> 401 returned:
                              - If refresh token present, POST /api/auth/refresh
                              - If refresh succeeds, retry original request
                              - If refresh fails, logout + redirect to /login

[Logout]        --> Clear tokens + currentUser$
              --> POST /api/auth/logout (when endpoint lands — currently no-op)
              --> Redirect to /login
```

**Persistence choice: sessionStorage, not localStorage.** Survives route
changes, cleared on tab close. The trade-off is users re-login per tab —
acceptable for an internal tool, safer than `localStorage` if XSS lands.

## Error handling

```
[Response 4xx/5xx] --> ErrorInterceptor reads ProblemDetails JSON
                  --> Maps by status:
                        400 -> 'Please check the highlighted fields.'
                        401 -> handled by JwtInterceptor (not here)
                        403 -> 'You don't have access to this resource.'
                        404 -> 'Not found.'
                        409 -> bubble the .detail field verbatim (it carries domain meaning)
                        5xx -> 'Something went wrong. Please try again.'
                  --> ErrorService.openSnackbar(message)
```

`ApiError` shape:

```typescript
export interface ApiError {
  status: number;
  title: string;        // ProblemDetails.title
  detail: string;       // ProblemDetails.detail (user-facing message)
  fieldErrors?: Record<string, string[]>;  // for 400 from FluentValidation
}
```

## Accessibility baseline

- Every interactive element reachable by Tab (use Material — it gives this for free, just don't `tabindex=-1`).
- Every form field has a `<mat-label>` and a `mat-error` per validator.
- All dialogs trap focus (mat-dialog default).
- Status colors are paired with text labels (color is not the only signal).
- `aria-live="polite"` on the snackbar host.
- Skip-link at the top of the shell for keyboard users.

## Test conventions

- `*.spec.ts` lives next to the file it tests.
- Component specs use the Angular testing harness (`TestBed.createComponent`); service / store specs use plain Jest.
- HTTP-touching specs use `provideHttpClientTesting()` + `HttpTestingController`.
- NgRx effects use `provideMockActions(() => actions$)`.
- One describe per file, one `beforeEach` for the harness, one `it` per behaviour.

## Convention: `data-testid`

Every meaningful interactive element in a template gets a `data-testid`
attribute following the pattern `{component}-{role}`. Examples:

```html
<button data-testid="asset-list-create-button" mat-raised-button (click)="openCreateDialog()">Create</button>
<mat-row data-testid="asset-list-row" *matRowDef="..."></mat-row>
<tr data-testid="asset-detail-assign-button" ...>
```

The dashboard spec asserts on `data-testid="dashboard-summary-card"` for the
card grid — keeps selectors stable across Material restyling.

---

## Sequencing

One commit per sub-task. The user implements against the specs; I review.

### D1 — Project scaffolding + core types (architecture foundation)

**What I deliver before you start:**
- `assetflow-ui/src/app/core/api/types.ts` — every backend DTO mirrored as `readonly` TypeScript types
- `assetflow-ui/src/app/shared/models/role.ts` — Role union + role hierarchy helpers
- `assetflow-ui/src/app/core/api/api.service.ts` skeleton with the resource-method signatures (no impl)
- `docs/AssetFlow_P4_Angular_Plan.md` — this file

**What you implement:**
- `app.config.ts` providers (`provideHttpClient`, `provideAnimations`, `provideStore`, `provideRouter`)
- `app.routes.ts` (the canonical routes above)
- `app.ts` minimal wrapper that renders `<app-shell>` once auth lands

**Done when:** `npm run build` produces a clean bundle, `npm test` is green.

### D2 — Auth service + interceptor + guards

**What I deliver:**
- `AuthService` spec (`auth.service.spec.ts`) — login / logout / refresh / currentUser$ / token storage
- `JwtInterceptor` spec — attaches Bearer, refreshes on 401, retries, redirects on refresh failure
- `ErrorInterceptor` spec — maps status codes to user messages via ErrorService
- `authGuard` + `roleGuard` specs — `canActivate` / `canActivateChild` with mocked AuthService

**What you implement:**
- The four files above against the specs

**Done when:** `npm test -- --testPathPattern=core/auth` is green; manual `curl` flow documented.

### D3 — App shell + login

**Design doc:** `docs/AssetFlow_P4_Shell_Design.md` (component tree, role-filtered nav, layout breakpoints)

**What I deliver:**
- Login form reactive-validation spec (email format, password min length)
- Login design doc (layout, error states, redirect-after-login)

**What you implement:**
- `features/auth/login.component.ts`
- `features/shell/shell.component.ts`

**Done when:** Login round-trips through the real API; shell renders with role-filtered nav.

### D4 — Dashboard

**What I deliver:**
- Dashboard component spec — 4 summary cards + doughnut + bar + warranty table
- `DashboardEffects` spec — dispatches LoadSummary, LoadAssetsByStatus, LoadAssignmentsByDepartment, LoadWarrantyExpiring
- `DashboardSelectors` spec — exposes `summary$`, `scope$`, `isLoading$`, `error$`

**What you implement:**
- `store/dashboard/*` — actions, reducer, selectors, effects
- `features/dashboard/dashboard.component.ts` — layout + chart wiring

**Done when:** Dashboard renders all four widgets from live API data; "unknown" scope renders the placeholder copy.

### D5 — Assets feature (list + detail + form)

**Design doc:** `docs/AssetFlow_P4_Assets_Design.md` (component tree, table columns, form fields, assign/return flow)

**What I deliver:**
- `AssetsEffects` spec — Load, Create, Update, Assign, Return
- `AssetsSelectors` spec — filtered paged list, current asset, loading flags

**What you implement:**
- `store/assets/*`
- `features/assets/asset-list.component.ts`
- `features/assets/asset-detail.component.ts`
- `features/assets/asset-form-dialog.component.ts`

**Done when:** Full CRUD round-trip works against the live API; specs are green.

### D6 — Shared components + final wiring

**What I deliver:**
- `status-chip.component.ts` + spec (color per AssetStatus / IssueStatus, a11y text label)
- `empty-state.component.ts` (presentational; no spec needed)
- `relative-date.pipe.ts` + spec

**What you implement:**
- Apply these across all features

**Done when:** Every list view uses `<app-status-chip>`, every empty list uses `<app-empty-state>`.

### D7 — README + dev workflow doc

**What I deliver:**
- `assetflow-ui/README.md` rewrite — prerequisites, `npm ci`, env vars (`API_BASE_URL`), `npm start`, `npm test`, `npm run build`

**What you implement:** nothing for this one.

---

## Risk + open questions

1. **CORS:** the API must allow `http://localhost:4200`. Confirm in `Program.cs` during D1; if missing, add it.
2. **OpenAPI drift:** the TS types in `core/api/types.ts` are hand-maintained mirrors. If the backend changes, these drift silently. Mitigation: a comment at the top of `types.ts` pointing at `/openapi/v1.json` and a one-line note that they should be re-checked after backend changes. (Generating types from OpenAPI is out of scope for the portfolio — the surface is small enough to mirror by hand.)
3. **Refresh-token race:** if two requests 401 simultaneously, both fire refresh calls. The interceptor must dedupe. Spec covers this case.
4. **Token expiry clock skew:** JWT `exp` is UTC; the browser's `Date.now()` is local. AuthService uses `Date.now()` against the stored `accessTokenExpiresAt` (which the server already returned as DateTimeOffset). No client clock math required.

---

## Out of scope for P4

- NgRx devtools (use the Redux DevTools extension manually if needed)
- E2E (Playwright / Cypress) — P5 candidate
- Asset image uploads — no backend support yet
- i18n — English only
- Dark mode — Material's default theme only
- Service worker / PWA — deferred to P7

---

## Verification (overall)

- `npm run build` produces a clean bundle
- `npm test` is green (target: ~80 specs)
- `npm start` against the live API at `http://localhost:5273` (or whatever `API_BASE_URL` says) renders the login → dashboard → assets flow
- Every endpoint used has at least one assertion in a Jest spec

## Time estimate

| Step | Time | Risk |
|---|---|---|
| D1 — Scaffolding + types | 30 min (mine) + 30 min (yours) | Low |
| D2 — Auth + interceptors | 1.5 hrs | Medium (refresh-race + 401 retry are the only real bugs) |
| D3 — Shell + login | 1 hr | Low |
| D4 — Dashboard | 2 hrs | Medium (chart wiring is fiddly) |
| D5 — Assets feature | 2.5 hrs | Medium (form validation + assign/return dialogs) |
| D6 — Shared components | 30 min | Low |
| D7 — README | 15 min | Low |
| **Total** | **~8 hrs architecture+specs / ~8 hrs implementation** | |
