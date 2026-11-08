import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { Role } from '../../core/api/types';

/**
 * A navigation entry in the sidenav.
 */
interface NavItem {
  readonly label: string;
  readonly route: string;
  readonly testId: string;
  /** The roles that may see this entry. Admin always sees everything. */
  readonly allowedRoles: readonly Role[];
}

/**
 * The application shell: toolbar + sidenav + routed content.
 *
 * The nav is role-filtered from `AuthService.currentUser().roles`.
 * Admin outranks every other role, so an Admin sees every entry
 * regardless of its `allowedRoles` list.
 */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule,
    MatIconModule,
    MatSidenavModule,
    MatToolbarModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  template: `
    <a class="skip-link" href="#main-content">Skip to main content</a>

    <mat-toolbar color="primary" data-testid="shell-toolbar">
      @if (isMobile()) {
        <button
          mat-icon-button
          type="button"
          aria-label="Toggle navigation"
          data-testid="shell-sidenav-toggle"
          (click)="sidenav.toggle()"
        >
          <mat-icon>menu</mat-icon>
        </button>
      }
      <span class="shell__brand">AssetFlow</span>
      <span class="shell__spacer"></span>
      <span class="shell__email" data-testid="shell-current-user-email">{{ email() }}</span>
      <button
        mat-button
        type="button"
        data-testid="shell-logout-button"
        (click)="logout()"
      >
        Logout
      </button>
    </mat-toolbar>

    <mat-sidenav-container class="shell__container">
      <mat-sidenav
        #sidenav
        class="shell__sidenav"
        [mode]="isMobile() ? 'over' : 'side'"
        [opened]="!isMobile()"
        data-testid="shell-sidenav"
      >
        <nav class="shell__nav" aria-label="Main navigation">
          @for (item of visibleNavItems(); track item.route) {
            <a
              class="shell__nav-link"
              [routerLink]="item.route"
              routerLinkActive="shell__nav-link--active"
              [attr.data-testid]="item.testId"
            >
              {{ item.label }}
            </a>
          }
        </nav>
      </mat-sidenav>

      <mat-sidenav-content class="shell__content">
        <main id="main-content" class="shell__main">
          <router-outlet />
        </main>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: [
    `
      .skip-link {
        position: absolute;
        left: -9999px;
        top: 0;
        z-index: 100;
        padding: 0.5rem 1rem;
        background: var(--mat-sys-surface);
        color: var(--mat-sys-on-surface);
      }
      .skip-link:focus {
        left: 0;
      }
      .shell__brand {
        font: var(--mat-sys-title-large);
      }
      .shell__spacer {
        flex: 1 1 auto;
      }
      .shell__email {
        margin-right: 0.5rem;
        font: var(--mat-sys-body-medium);
      }
      .shell__container {
        height: calc(100vh - 4rem);
      }
      .shell__sidenav {
        width: 14rem;
        padding: 0.75rem 0;
      }
      .shell__nav {
        display: flex;
        flex-direction: column;
      }
      .shell__nav-link {
        display: block;
        padding: 0.625rem 1rem;
        color: var(--mat-sys-on-surface-variant);
        text-decoration: none;
      }
      .shell__nav-link:hover {
        background: var(--mat-sys-surface-container);
      }
      .shell__nav-link--active {
        background: var(--mat-sys-secondary-container);
        color: var(--mat-sys-on-secondary-container);
        font-weight: 500;
      }
      .shell__content {
        background: var(--mat-sys-surface);
      }
      .shell__main {
        display: block;
        padding: 1.5rem;
      }
    `,
  ],
})
export class ShellComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly breakpointObserver = inject(BreakpointObserver);

  /** True when the viewport is narrower than 720px. */
  readonly isMobile = toSignal(
    this.breakpointObserver
      .observe([Breakpoints.Handset, '(max-width: 720px)'])
      .pipe(map((result) => result.matches)),
    { initialValue: false },
  );

  /** The signed-in user's email, or an empty string. */
  readonly email = signal('');

  /** Every nav entry the shell knows about. */
  private readonly navItems: readonly NavItem[] = [
    {
      label: 'Dashboard',
      route: '/dashboard',
      testId: 'shell-nav-dashboard',
      allowedRoles: ['Admin', 'Manager', 'Employee', 'Auditor'],
    },
    {
      label: 'Assets',
      route: '/assets',
      testId: 'shell-nav-assets',
      allowedRoles: ['Admin', 'Manager', 'Employee', 'Auditor'],
    },
  ];

  constructor() {
    // The nav visibility depends on the signed-in user's roles, which
    // are only known at runtime — so the list is derived rather than
    // static.
    this.email.set(this.auth.currentUser()?.email ?? '');
  }

  ngOnInit(): void {
    this.email.set(this.auth.currentUser()?.email ?? '');
  }

  /** The nav entries the current user is allowed to see. */
  visibleNavItems(): readonly NavItem[] {
    const user = this.auth.currentUser();
    if (!user) {
      return [];
    }

    const roles = user.roles;
    const isAdmin = roles.includes('Admin');

    return this.navItems.filter(
      (item) => isAdmin || item.allowedRoles.some((role) => roles.includes(role)),
    );
  }

  /** Clears the session and returns to the login page. */
  logout(): void {
    this.auth.logout();
  }
}
