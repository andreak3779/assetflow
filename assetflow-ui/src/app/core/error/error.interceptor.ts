import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { ErrorService } from './error.service';

/**
 * Extracts the RFC 7807 `detail` from an error body, when present.
 */
function problemDetail(error: HttpErrorResponse): string | null {
  const body: unknown = error.error;
  if (typeof body === 'object' && body !== null && 'detail' in body) {
    const detail = (body as { detail?: unknown }).detail;
    if (typeof detail === 'string' && detail.length > 0) {
      return detail;
    }
  }
  return null;
}

/**
 * Maps API failures onto snackbar messages.
 *
 * A 401 is left alone — `jwtInterceptor` owns token refresh and logout.
 * Every other failure shows a short message and is then re-thrown so
 * the calling feature can react to it.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const errorService = inject(ErrorService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const status = error.status;

        if (status === 401) {
          return throwError(() => error);
        }

        if (status === 400) {
          errorService.showSnackbar('Please check the highlighted fields.');
        } else if (status === 403) {
          errorService.showSnackbar("You don't have access to this resource.");
        } else if (status === 404) {
          errorService.showSnackbar('Not found.');
        } else if (status === 409) {
          errorService.showSnackbar(
            problemDetail(error) ?? 'The request conflicts with the current state.',
          );
        } else if (status >= 500) {
          errorService.showSnackbar('Something went wrong. Please try again.');
        } else {
          errorService.showSnackbar(`Request failed with status ${status}.`);
        }
      }

      return throwError(() => error);
    }),
  );
};