# AssetFlow P4 — App Shell Design

Companion to `AssetFlow_P4_Angular_Plan.md` (D3).

## Layout

```
+--------------------------------------------------------+
| <mat-toolbar color="primary">                          |
|   [☰] AssetFlow          [user@email] [Logout]         |
+--------------------------------------------------------+
| <mat-sidenav-container>                                |
| <mat-sidenav mode="side" opened>                       |
|                                                        |
|   [role-filtered nav items]                            |
|                                                        |
|   • Dashboard           (all authenticated)            |
|   • Assets              (all authenticated)            |
|                                                        |
| </mat-sidenav>                                         |
| <mat-sidenav-content>                                  |
|                                                        |
|   <router-outlet />                                    |
|                                                        |
| </mat-sidenav-content>                                 |
| </mat-sidenav-container>                                |
+--------------------------------------------------------+
| <a class="skip-link" href="#main">Skip to main</a>     |
+--------------------------------------------------------+
```

## Responsive

- `BreakpointObserver` watches `(max-width: 720px)`.
- Below 720px: sidenav `mode="over"`, hamburger button toggles it.
- At/above 720px: sidenav `mode="side"`, opened by default.

## Role-filtered nav

The shell reads `currentUser().roles` from `AuthService` and shows the
nav items the user is allowed to see. All items require authentication
(`authGuard` covers that). There's no role guard on the routes
themselves yet — that's a future hardening step. For now, every
authenticated user sees every nav item.

Future: hide the "Warranty" link from Employees, etc. — add a
`navItems` array of `{ label, route, allowedRoles }` and filter.

## Toolbar actions

- Email + Logout button. Clicking Logout calls `authService.logout()`.
- No menu / profile dropdown yet — single button is enough for now.

## Skip-link

`<a class="skip-link" href="#main-content">Skip to main content</a>`
visually hidden until focused. The `<main>` has `id="main-content"`.
Tab + Enter jumps focus past the toolbar/nav.

## Data-testid contract

```
[data-testid="shell-toolbar"]
[data-testid="shell-sidenav-toggle"]   (mobile only)
[data-testid="shell-nav-dashboard"]
[data-testid="shell-nav-assets"]
[data-testid="shell-logout-button"]
[data-testid="shell-current-user-email"]
```

## Error handling

The shell doesn't surface errors itself — `ErrorInterceptor` owns the
snackbar. The shell just renders `<router-outlet />`.

## Files

```
features/shell/
├── shell.component.ts            # <app-shell>, template, OnInit
└── shell.component.spec.ts       # smoke test: renders nav + outlet
```
