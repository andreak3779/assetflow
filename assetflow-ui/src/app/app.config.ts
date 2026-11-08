import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideStore } from '@ngrx/store';

import { routes } from './app.routes';
import { jwtInterceptor } from './core/auth/auth.interceptor';
import { errorInterceptor } from './core/error/error.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideStore(),
    // `jwtInterceptor` must come first: it owns the 401 refresh-and-retry,
    // so `errorInterceptor` never sees the original 401.
    provideHttpClient(withInterceptors([jwtInterceptor, errorInterceptor])),
  ],
};
