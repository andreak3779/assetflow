/**
 * Development environment configuration.
 *
 * The browser only ever talks to the Angular dev server on port 4200.
 * `proxy.conf.json` forwards `/api/*` to `backendOrigin`, so every
 * `HttpClient` request URL stays **relative** (`/api/assets`). That keeps
 * the app same-origin, which is what the CORS policy and the proxy both
 * assume.
 *
 * `backendOrigin` is the real API address — the API's default `http`
 * launch profile (`src/AssetFlow.API/Properties/launchSettings.json`).
 * Use it for display purposes or a direct (non-proxied) call; do NOT
 * prefix it onto request URLs.
 */
export const environment = {
  production: false,
  /** Same-origin base for HttpClient URLs. Intentionally empty. */
  apiBaseUrl: '',
  /** The real backend address the dev-server proxy forwards to. */
  backendOrigin: 'http://localhost:5273',
};
