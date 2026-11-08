import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, catchError, finalize, shareReplay, switchMap, throwError } from 'rxjs';

import { LoginResult } from '../api/types';
import { AuthService } from './auth.service';

/** The endpoint that exchanges a refresh token — never retried on 401. */
const REFRESH_URL = '/api/auth/refresh';

/**
 * The single in-flight refresh call shared by every request that hits a
 * 401 at the same time. Reset when the refresh settles.
 */
let refreshInFlight: Observable<LoginResult> | null = null;

/** Reads the HTTP status off an error, whatever shape it arrives in. */
function statusOf(error: unknown): number | undefined {
  if (error instanceof HttpErrorResponse) {
    return error.status;
  }
  if (typeof error === 'object' && error !== null && 'status' in error) {
    const status = (error as { status?: unknown }).status;
    return typeof status === 'number' ? status : undefined;
  }
  return undefined;
}

/** Clones a request with a fresh `Authorization` header. */
function withToken(req: HttpRequest<unknown>, token: string): HttpRequest<unknown> {
  return req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}

/**
 * Returns the shared refresh observable, creating it on first use.
 *
 * `shareReplay` keeps the single HTTP call alive for every concurrent
 * subscriber; `finalize` clears the reference once it settles so the
 * next 401 starts a brand-new refresh.
 */
function refreshOnce(auth: AuthService): Observable<LoginResult> {
  if (!refreshInFlight) {
    refreshInFlight = auth.refresh().pipe(
      finalize(() => {
        refreshInFlight = null;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
  }
  return refreshInFlight;
}

/**
 * Attaches the bearer token to outgoing requests and transparently
 * refreshes it once when the API answers 401.
 *
 * Anonymous requests pass through untouched — no header is attached.
 */
export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken();

  const outgoing = token ? withToken(req, token) : req;

  return next(outgoing).pipe(
    catchError((error: unknown) => {
      if (statusOf(error) !== 401 || req.url === REFRESH_URL) {
        return throwError(() => error);
      }

      return refreshOnce(auth).pipe(
        switchMap((result) => next(withToken(req, result.accessToken))),
        catchError(() => {
          auth.logout();
          return throwError(() => error);
        }),
      );
    }),
  );
};