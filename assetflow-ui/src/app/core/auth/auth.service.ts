import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, Signal, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap, throwError } from 'rxjs';

import { ApiService } from '../api/api.service';
import { CurrentUser, LoginResult, Role } from '../api/types';

/** The exact JSON shape persisted under `sessionStorage['assetflow.auth']`. */
interface StoredSession {
  readonly accessToken: string;
  readonly refreshToken: string;
  /** ISO-8601 timestamp — the backend's `accessTokenExpiresAt`. */
  readonly accessTokenExpiresAt: string;
  readonly userId: string;
  readonly email: string;
  readonly roles: readonly Role[];
}

/** The role names the backend emits today. Unknown names are discarded. */
const KNOWN_ROLES: readonly Role[] = ['Admin', 'Manager', 'Employee', 'Auditor'];

/**
 * Filters a wire role list down to the roles the UI understands, so a
 * future backend role cannot leak into the UI's type domain.
 */
function toKnownRoles(roles: readonly string[] | undefined): Role[] {
  return (roles ?? []).filter((role): role is Role =>
    (KNOWN_ROLES as readonly string[]).includes(role),
  );
}

/**
 * Holds the signed-in session: the tokens, the current user signal and
 * the sessionStorage persistence.
 *
 * The access token is considered valid until `accessTokenExpiresAt`;
 * an expired stored session is never hydrated into `currentUser`.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  /** sessionStorage key. */
  readonly STORAGE_KEY: string = 'assetflow.auth';

  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  private readonly _currentUser = signal<CurrentUser | null>(null);

  /** The current user, or `null` when unauthenticated. A signal, not an Observable. */
  readonly currentUser: Signal<CurrentUser | null> = this._currentUser.asReadonly();

  /** The persisted session, including the refresh token. */
  private session: StoredSession | null = null;

  constructor() {
    this.init();
  }

  /**
   * Hydrates from sessionStorage without any network call. The session is
   * only applied when the stored access token has not expired.
   */
  init(): void {
    const raw = sessionStorage.getItem(this.STORAGE_KEY);
    if (!raw) {
      return;
    }

    let stored: StoredSession;
    try {
      stored = JSON.parse(raw) as StoredSession;
    } catch {
      return;
    }

    if (
      !stored ||
      typeof stored.accessToken !== 'string' ||
      typeof stored.refreshToken !== 'string' ||
      typeof stored.accessTokenExpiresAt !== 'string'
    ) {
      return;
    }

    const roles = toKnownRoles(stored.roles);
    this.session = { ...stored, roles };

    const expiresAt = Date.parse(stored.accessTokenExpiresAt);
    if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      // Expired: stay unauthenticated, but keep the refresh token so a
      // 401 can still exchange it for a fresh access token.
      this._currentUser.set(null);
      return;
    }

    this._currentUser.set({
      userId: stored.userId,
      email: stored.email,
      roles,
      accessTokenExpiresAtEpochMs: expiresAt,
    });
  }

  /** POST /api/auth/login — persists the session and hydrates `currentUser`. */
  login(email: string, password: string): Observable<LoginResult> {
    return this.api.login(email, password).pipe(tap((result) => this.applySession(result)));
  }

  /** POST /api/auth/refresh — replaces the stored tokens and updates `currentUser`. */
  refresh(): Observable<LoginResult> {
    const refreshToken = this.session?.refreshToken;
    if (!refreshToken) {
      return throwError(
        () => new HttpErrorResponse({ status: 401, statusText: 'Unauthorized' }),
      );
    }
    return this.api.refresh(refreshToken).pipe(tap((result) => this.applySession(result)));
  }

  /** Clears the session and redirects to the login page. */
  logout(): void {
    sessionStorage.removeItem(this.STORAGE_KEY);
    this.session = null;
    this._currentUser.set(null);
    this.router.navigate(['/login']);
  }

  /** `true` when a non-expired session is loaded. */
  isAuthenticated(): boolean {
    return this.currentUser() !== null;
  }

  /** `true` when the user holds the Admin role. */
  isAdmin(): boolean {
    return this.currentUser()?.roles.includes('Admin') ?? false;
  }

  /**
   * `true` when the user holds the Manager role exactly.
   *
   * The service spec asserts that an Admin is *not* a Manager, so callers
   * that mean "Manager or above" combine this with `isAdmin()` — the
   * same pattern the assets design document uses.
   */
  isManager(): boolean {
    return this.currentUser()?.roles.includes('Manager') ?? false;
  }

  /** The current access token, or `null` when unauthenticated. */
  accessToken(): string | null {
    if (!this.currentUser()) {
      return null;
    }
    return this.session?.accessToken ?? null;
  }

  /** Applies a fresh login/refresh result to the signal and sessionStorage. */
  private applySession(result: LoginResult): void {
    const roles = toKnownRoles(result.roles);
    const expiresAt = Date.parse(result.accessTokenExpiresAt);

    const session: StoredSession = {
      accessToken: result.accessToken,
      refreshToken: result.refreshToken,
      accessTokenExpiresAt: result.accessTokenExpiresAt,
      userId: result.userId,
      email: result.email,
      roles,
    };

    this.session = session;
    sessionStorage.setItem(this.STORAGE_KEY, JSON.stringify(session));
    this._currentUser.set({
      userId: result.userId,
      email: result.email,
      roles,
      accessTokenExpiresAtEpochMs: Number.isFinite(expiresAt) ? expiresAt : Date.now(),
    });
  }
}
