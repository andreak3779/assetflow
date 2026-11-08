import { setupZoneTestEnv } from 'jest-preset-angular/setup-env/zone';

// jsdom has no canvas implementation. Chart.js (via ng2-charts) calls
// `HTMLCanvasElement.prototype.getContext` the moment a chart directive
// is constructed, which throws "Not implemented" and fails every
// dashboard spec that renders a chart. jest-canvas-mock supplies a
// no-op 2D context so the chart directive can initialise; the specs
// assert on DOM structure, not on pixels.
import 'jest-canvas-mock';

// jsdom also has no ResizeObserver. Chart.js's responsive mode
// constructs one to watch the canvas' container, which throws
// "ReferenceError: ResizeObserver is not defined". A no-op stub is
// enough — the chart never actually needs to resize in a test.
globalThis.ResizeObserver ??= class {
  observe(): void {
    /* no-op */
  }
  unobserve(): void {
    /* no-op */
  }
  disconnect(): void {
    /* no-op */
  }
} as unknown as typeof ResizeObserver;

setupZoneTestEnv();
