import { Pipe, PipeTransform } from '@angular/core';

/**
 * Renders a date as a human-readable relative phrase ("in 12 days",
 * "3 days ago").
 *
 * Accepts the two date shapes the API returns:
 *  - `DateOnly` (`'2026-12-01'`) — warranty expiry, scheduled date.
 *  - `DateTimeOffset` (ISO-8601) — assignment timestamps.
 *
 * A `DateOnly` is parsed as UTC midnight so the day arithmetic doesn't
 * shift with the viewer's time zone.
 */
@Pipe({ name: 'relativeDate', pure: true })
export class RelativeDatePipe implements PipeTransform {
  transform(value: string | Date | null | undefined): string {
    if (value === null || value === undefined || value === '') {
      return '';
    }

    const date = value instanceof Date ? value : this.parse(value);
    if (date === null || Number.isNaN(date.getTime())) {
      return '';
    }

    const diffMs = date.getTime() - Date.now();
    const diffDays = Math.round(diffMs / 86_400_000);

    if (diffDays === 0) {
      return 'today';
    }
    if (diffDays === 1) {
      return 'tomorrow';
    }
    if (diffDays === -1) {
      return 'yesterday';
    }
    if (diffDays > 0) {
      return `in ${diffDays} days`;
    }
    return `${Math.abs(diffDays)} days ago`;
  }

  /** Parses either a `DateOnly` (`'2026-12-01'`) or an ISO-8601 timestamp. */
  private parse(value: string): Date | null {
    const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(value);
    return new Date(dateOnly ? `${value}T00:00:00Z` : value);
  }
}
