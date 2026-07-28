import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <header>
      <h1>AssetFlow</h1>
      <p>🚧 In Development</p>
    </header>
    <main>
      <router-outlet />
    </main>
  `,
  styles: [`
    :host { display: block; font-family: system-ui, sans-serif; }
    header { padding: 1.5rem; text-align: center; }
    h1 { margin: 0; font-size: 2rem; }
    main { padding: 1rem; }
  `]
})
export class App {
  protected readonly title = signal('assetflow-ui');
}
