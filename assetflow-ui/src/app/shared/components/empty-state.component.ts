import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/**
 * Placeholder shown when a list or section has no data.
 *
 * Carries the `dashboard-empty-state` test id so the dashboard spec can
 * assert the empty state appears when a report returns zero rows.
 */
@Component({
  selector: 'app-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state" data-testid="dashboard-empty-state">
      <p class="empty-state__message">{{ message() }}</p>
      @if (actionLabel()) {
        <button type="button" class="empty-state__action" (click)="action.emit()">
          {{ actionLabel() }}
        </button>
      }
    </div>
  `,
  styles: [
    `
      .empty-state {
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        gap: 0.75rem;
        padding: 2rem 1rem;
        text-align: center;
        color: var(--mat-sys-on-surface-variant);
      }
      .empty-state__message {
        margin: 0;
      }
      .empty-state__action {
        cursor: pointer;
        border: 1px solid var(--mat-sys-outline);
        border-radius: 0.25rem;
        background: transparent;
        color: var(--mat-sys-primary);
        padding: 0.375rem 0.875rem;
        font: inherit;
      }
    `,
  ],
})
export class EmptyStateComponent {
  /** The message shown when there is nothing to display. */
  readonly message = input<string>('Nothing to show yet.');

  /** Optional call-to-action label. When absent, no button is rendered. */
  readonly actionLabel = input<string | null>(null);

  /** Emits when the call-to-action is clicked. */
  readonly action = output<void>();
}
