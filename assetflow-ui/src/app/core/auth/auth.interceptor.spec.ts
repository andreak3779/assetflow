import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { jwtInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';
import { ApiService } from '../api/api.service';
import { LoginResult, Role } from '../api/types';

/**
 * jwtInterceptor contract:
 *   - Attaches `Authorization: Bearer <accessToken>` to every request
 *     when the user is authenticated.
 *   - Anonymous requests pass through unchanged.
 *   - On 401, attempts a single refresh:
 *     - If refresh succeeds, retries the original request with the
 *       NEW access token and returns the new response.
 *     - If refresh fails (network or 401), logs out and re-throws.
 *   - Does NOT retry on 401 from the refresh endpoint itself
 *     (infinite-loop guard).
 */

describe('jwtInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let auth: AuthService;
  let router: Router;

  const futureExpiry = new Date(Date.now() + 15 * 60 * 1000).toISOString();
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
      providers: [
        provideHttpClient(withInterceptors([jwtInterceptor])),
        provideHttpClientTesting(),
        AuthService,
        ApiService,
        { provide: Router, useValue: { navigate: jest.fn() } },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
    router = TestBed.inject(Router);

    // Default to authenticated.
    auth.login('alice@example.com', 'pw').subscribe();
    httpTesting.expectOne('/api/auth/login').flush(loginResult);
    httpTesting.verify();
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('attaches the Bearer token when authenticated', () => {
    http.get('/api/assets').subscribe();
    const req = httpTesting.expectOne('/api/assets');
    expect(req.request.headers.get('Authorization')).toBe('Bearer access-1');
    req.flush([]);
  });

  it('does NOT attach the Bearer token when unauthenticated', () => {
    auth.logout();
    httpTesting.verify();

    http.get('/api/assets').subscribe();
    const req = httpTesting.expectOne('/api/assets');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush([]);
  });

  it('refreshes + retries on a single 401', (done) => {
    http.get('/api/assets').subscribe({
      next: () => done(),
      error: () => done(new Error('expected retry to succeed')),
    });

    // First request fails 401.
    const original = httpTesting.expectOne('/api/assets');
    original.flush({ title: 'Unauthorized', status: 401 }, { status: 401, statusText: 'Unauthorized' });

    // Interceptor fires the refresh call.
    const refresh = httpTesting.expectOne('/api/auth/refresh');
    expect(refresh.request.method).toBe('POST');
    refresh.flush({ ...loginResult, accessToken: 'access-2', refreshToken: 'refresh-2' });

    // Original request is retried with the NEW token.
    const retried = httpTesting.expectOne('/api/assets');
    expect(retried.request.headers.get('Authorization')).toBe('Bearer access-2');
    retried.flush([]);
  });

  it('logs out + rethrows when the refresh itself fails', (done) => {
    http.get('/api/assets').subscribe({
      next: () => done(new Error('expected to fail')),
      error: (err) => {
        expect(err.status).toBe(401);
        expect(auth.currentUser()).toBeNull();
        expect(router.navigate).toHaveBeenCalledWith(['/login']);
        done();
      },
    });

    httpTesting.expectOne('/api/assets').flush(
      { title: 'Unauthorized', status: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );

    httpTesting.expectOne('/api/auth/refresh').flush(
      { title: 'Invalid token', status: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
  });

  it('does not retry the refresh endpoint itself (infinite-loop guard)', () => {
    // Hit the refresh endpoint directly.
    http.post('/api/auth/refresh', { refreshToken: 'x' }).subscribe({
      error: () => undefined,
    });

    const req = httpTesting.expectOne('/api/auth/refresh');
    req.flush({ title: 'Invalid token', status: 401 }, { status: 401, statusText: 'Unauthorized' });

    // Only one request — no second refresh call.
    httpTesting.expectNone((r) => r.url === '/api/auth/refresh');
  });
});
