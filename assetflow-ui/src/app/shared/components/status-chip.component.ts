import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { AssetIssueStatus, AssetStatus, MaintenanceStatus } from '../../core/api/types';

/**
 * Colour-coded status chip for an asset, issue, or maintenance record.
 *
 * The backend serialises every enum as its `ToString()` name, so the
 * chip matches on the exact string rather than on an ordinal.
 */
@Component({
  selector: 'app-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="status-chip" [attr.data-status]="status()">{{ labelText() }}</span>`,
  styles: [
    `
      .status-chip {
        display: inline-block;
        padding: 0.125rem 0.5rem;
        border-radius: 0.75rem;
        font-size: 0.75rem;
        font-weight: 500;
        line-height: 1.5;
        white-space: nowrap;
        border: 1px solid transparent;
      }
      .status-chip[data-status='Available'] {
        background-color: var(--mat-sys-tertiary-container);
        color: var(--mat-sys-on-tertiary-container);
      }
      .status-chip[data-status='Assigned'] {
        background-color: var(--mat-sys-primary-container);
        color: var(--mat-sys-on-primary-container);
      }
      .status-chip[data-status='UnderMaintenance'] {
        background-color: var(--mat-sys-surface-variant);
        color: var(--mat-sys-on-surface-variant);
      }
      .status-chip[data-status='Retired'],
      .status-chip[data-status='Disposed'] {
        background-color: var(--mat-sys-surface-container-highest);
        color: var(--mat-sys-on-surface-variant);
      }
      .status-chip[data-status='Open'] {
        background-color: var(--mat-sys-error-container);
        color: var(--mat-sys-on-error-container);
      }
      .status-chip[data-status='InProgress'] {
        background-color: var(--mat-sys-secondary-container);
        color: var(--mat-sys-on-secondary-container);
      }
      .status-chip[data-status='Resolved'],
      .status-chip[data-status='Completed'] {
        background-color: var(--mat-sys-tertiary-container);
        color: var(--mat-sys-on-tertiary-container);
      }
      .status-chip[data-status='Closed'],
      .status-chip[data-status='Cancelled'] {
        background-color: var(--mat-sys-surface-container-highest);
        color: var(--mat-sys-on-surface-variant);
      }
    `,
  ],
})
export class StatusChipComponent {
  /** The status to display — asset, issue, or maintenance status. */
  readonly status = input.required<AssetStatus | AssetIssueStatus | MaintenanceStatus | string>();

  /** Optional override for the displayed text. Defaults to the status itself. */
  readonly label = input<string | null>(null);

  readonly labelText = (): string => this.label() ?? this.status();
}
