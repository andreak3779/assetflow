import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { authGuard } from './auth.guard';
import { roleGuard } from './role.guard';
import { AuthService } from './auth.service';
import { ApiService } from '../api/api.service';
import { Role } from '../api/types';

/**
 * authGuard + roleGuard contracts:
 *   - authGuard: returns UrlTree(['/login']) when unauthenticated,
 *     returns true otherwise.
 *   - roleGuard(roles): returns true if the user has any of the listed
 *     roles; returns UrlTree(['/dashboard']) (with a queryParam the
 *     shell surfaces) when they don't.
 */

describe('authGuard', () => {
  let auth: AuthService;
  let router: Router;
  let mockNavigate: jest.Mock;

  beforeEach(() => {
    sessionStorage.clear();
    mockNavigate = jest.fn();
    TestBed.configureTestingModule({
      providers: [
        AuthService,
        ApiService,
        {
          provide: Router,
          useValue: {
            navigate: mockNavigate,
            createUrlTree: (commands: unknown[]) => ({ commands } as unknown as UrlTree),
            parseUrl: (url: string) => ({ url } as unknown as UrlTree),
          },
        },
      ],
    });
    auth = TestBed.inject(AuthService);
    router = TestBed.inject(Router);
  });

  it('allows access when the user is authenticated', () => {
    // Seed authenticated state directly.
    auth.login('alice@example.com', 'pw').subscribe();
    // The login call has already been made; bypass the HTTP setup — we
    // only care about the guard, so call the signal setter directly.
    (auth as unknown as { currentUser: () => unknown }).currentUser = () => ({
      userId: 'u',
      email: 'e',
      roles: ['Admin'] as readonly Role[],
      accessTokenExpiresAtEpochMs: Date.now() + 60_000,
    });

    const result = TestBed.runInInjectionContext(() => authGuard({} as never, {} as never));
    expect(result).toBe(true);
  });

  it('redirects to /login when unauthenticated', () => {
    const result = TestBed.runInInjectionContext(() => authGuard({} as never, {} as never));
    // UrlTree with /login command
    expect(result).toEqual(expect.objectContaining({ commands: ['/login'] }));
  });
});

describe('roleGuard', () => {
  let auth: AuthService;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        AuthService,
        ApiService,
        {
          provide: Router,
          useValue: {
            navigate: jest.fn(),
            createUrlTree: (commands: unknown[], extras?: { queryParams?: Record<string, unknown> }) =>
              ({ commands, queryParams: extras?.queryParams } as unknown as UrlTree),
          },
        },
      ],
    });
    auth = TestBed.inject(AuthService);
  });

  function asUser(roles: readonly Role[]) {
    (auth as unknown as { currentUser: () => unknown }).currentUser = () => ({
      userId: 'u',
      email: 'e',
      roles,
      accessTokenExpiresAtEpochMs: Date.now() + 60_000,
    });
  }

  it('allows access when the user has any of the required roles', () => {
    asUser(['Manager']);
    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin', 'Manager'])({} as never, {} as never),
    );
    expect(result).toBe(true);
  });

  it('redirects to /dashboard when the user has none of the required roles', () => {
    asUser(['Employee']);
    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin', 'Auditor'])({} as never, {} as never),
    );
    expect(result).toEqual(
      expect.objectContaining({ commands: ['/dashboard'], queryParams: { denied: 'true' } }),
    );
  });

  it('allows access when the user has the Admin role for any check', () => {
    asUser(['Admin']);
    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Auditor'])({} as never, {} as never),
    );
    // Admin outranks Auditor — should be allowed.
    expect(result).toBe(true);
  });
});
