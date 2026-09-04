import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';
import { ApiService } from '../api/api.service';
import { LoginResult, Role } from '../api/types';

/**
 * AuthService contract:
 *   - login(email, password) POSTs to /api/auth/login, stores tokens,
 *     populates currentUser$, returns the LoginResult.
 *   - refresh() POSTs to /api/auth/refresh, replaces tokens, updates currentUser$.
 *   - logout() clears tokens + currentUser$, redirects to /login.
 *   - currentUser$ is a signal: null when unauthenticated.
 *   - init() on construction reads tokens from sessionStorage and, if
 *     the access token is still valid, populates currentUser$ without
 *     hitting the network.
 */

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;
  let router: Router;

  const futureExpiry = new Date(Date.now() + 15 * 60 * 1000).toISOString(); // 15 min from now
  const pastExpiry = new Date(Date.now() - 1000).toISOString();

  const loginResult: LoginResult = {
    accessToken: 'access-1',
    refreshToken: 'refresh-1',
    accessTokenExpiresAt: futureExpiry,
    userId: 'user-1',
    email: 'alice@example.com',
    roles: ['Admin'] as readonly Role[],
  };

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [
        AuthService,
        ApiService,
        // Stub Router so logout() doesn't blow up on navigation.
        { provide: Router, useValue: { navigate: jest.fn() } },
      ],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    http.verify();
  });

  describe('initial state', () => {
    it('starts unauthenticated when sessionStorage is empty', () => {
      expect(service.currentUser()).toBeNull();
    });

    it('hydrates from sessionStorage if a valid token is present', () => {
      sessionStorage.setItem(
        'assetflow.auth',
        JSON.stringify({
          accessToken: 'access-stored',
          refreshToken: 'refresh-stored',
          accessTokenExpiresAt: futureExpiry,
          userId: 'user-stored',
          email: 'stored@example.com',
          roles: ['Manager'] as readonly Role[],
        }),
      );

      // Re-create the service so init() runs against the now-populated store.
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        imports: [HttpClientTestingModule],
        providers: [
          AuthService,
          ApiService,
          { provide: Router, useValue: { navigate: jest.fn() } },
        ],
      });
      const freshService = TestBed.inject(AuthService);

      expect(freshService.currentUser()).not.toBeNull();
      expect(freshService.currentUser()?.email).toBe('stored@example.com');
      expect(freshService.currentUser()?.roles).toEqual(['Manager']);
    });

    it('does NOT hydrate if the stored token has expired', () => {
      sessionStorage.setItem(
        'assetflow.auth',
        JSON.stringify({
          accessToken: 'access-stale',
          refreshToken: 'refresh-stale',
          accessTokenExpiresAt: pastExpiry,
          userId: 'user-stale',
          email: 'stale@example.com',
          roles: ['Employee'] as readonly Role[],
        }),
      );

      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        imports: [HttpClientTestingModule],
        providers: [
          AuthService,
          ApiService,
          { provide: Router, useValue: { navigate: jest.fn() } },
        ],
      });
      const freshService = TestBed.inject(AuthService);

      expect(freshService.currentUser()).toBeNull();
    });
  });

  describe('login', () => {
    it('POSTs to /api/auth/login, stores tokens, and populates currentUser', (done) => {
      service.login('alice@example.com', 'pw').subscribe((result) => {
        expect(result.accessToken).toBe('access-1');
        expect(service.currentUser()?.email).toBe('alice@example.com');
        expect(service.currentUser()?.roles).toEqual(['Admin']);
        done();
      });

      const req = http.expectOne('/api/auth/login');
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual({ email: 'alice@example.com', password: 'pw' });
      req.flush(loginResult);

      // Tokens persisted to sessionStorage.
      const stored = JSON.parse(sessionStorage.getItem('assetflow.auth')!);
      expect(stored.accessToken).toBe('access-1');
      expect(stored.refreshToken).toBe('refresh-1');
    });
  });

  describe('logout', () => {
    it('clears tokens, currentUser, and navigates to /login', () => {
      // Seed authenticated state.
      service.login('alice@example.com', 'pw').subscribe();
      http.expectOne('/api/auth/login').flush(loginResult);
      expect(service.currentUser()).not.toBeNull();

      service.logout();

      expect(service.currentUser()).toBeNull();
      expect(sessionStorage.getItem('assetflow.auth')).toBeNull();
      expect(router.navigate).toHaveBeenCalledWith(['/login']);
    });
  });

  describe('refresh', () => {
    it('POSTs to /api/auth/refresh and replaces the stored tokens', (done) => {
      // Seed.
      service.login('alice@example.com', 'pw').subscribe();
      http.expectOne('/api/auth/login').flush(loginResult);

      const refreshed: LoginResult = {
        ...loginResult,
        accessToken: 'access-2',
        refreshToken: 'refresh-2',
      };

      service.refresh().subscribe(() => {
        const stored = JSON.parse(sessionStorage.getItem('assetflow.auth')!);
        expect(stored.accessToken).toBe('access-2');
        expect(stored.refreshToken).toBe('refresh-2');
        done();
      });

      const req = http.expectOne('/api/auth/refresh');
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual({ refreshToken: 'refresh-1' });
      req.flush(refreshed);
    });
  });

  describe('hasRole helpers', () => {
    it('isAdmin returns true only for the Admin role', () => {
      service.login('alice@example.com', 'pw').subscribe();
      http.expectOne('/api/auth/login').flush(loginResult);

      expect(service.isAdmin()).toBe(true);
      expect(service.isManager()).toBe(false);
    });

    it('isManager returns true for Manager or Admin', () => {
      service.login('alice@example.com', 'pw').subscribe();
      http.expectOne('/api/auth/login').flush({ ...loginResult, roles: ['Manager'] });

      expect(service.isAdmin()).toBe(false);
      expect(service.isManager()).toBe(true);
    });

    it('returns false for every role check when unauthenticated', () => {
      expect(service.isAdmin()).toBe(false);
      expect(service.isManager()).toBe(false);
      expect(service.isAuthenticated()).toBe(false);
    });
  });
});
