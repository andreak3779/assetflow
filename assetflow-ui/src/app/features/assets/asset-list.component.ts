import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';

import { ApiService } from '../../core/api/api.service';
import { AssetDto, AssetStatus, CategoryDto } from '../../core/api/types';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { StatusChipComponent } from '../../shared/components/status-chip.component';

/**
 * Asset list — paged, filterable table.
 *
 * Paging is server-driven (`pageNumber` + `pageSize`). The status
 * filter is also server-driven; the name/tag search is client-side
 * because the backend has no name filter yet.
 */
@Component({
  selector: 'app-asset-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule,
    MatCardModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatTableModule,
    RouterLink,
    EmptyStateComponent,
    StatusChipComponent,
  ],
  template: `
    <section class="assets">
      <header class="assets__header">
        <h1 class="assets__title">Assets</h1>
      </header>

      <mat-card class="assets__filters">
        <mat-card-content class="assets__filters-row">
          <label class="assets__filter">
            <span class="assets__filter-label">Status</span>
            <select
              class="assets__select"
              data-testid="asset-filter-status"
              [value]="statusFilter()"
              (change)="onStatusChange($event)"
            >
              <option value="">All</option>
              @for (status of statuses; track status) {
                <option [value]="status">{{ status }}</option>
              }
            </select>
          </label>

          <label class="assets__filter">
            <span class="assets__filter-label">Search</span>
            <input
              class="assets__input"
              type="search"
              placeholder="Tag or name"
              data-testid="asset-filter-search"
              [value]="search()"
              (input)="onSearchChange($event)"
            />
          </label>
        </mat-card-content>
      </mat-card>

      @if (loading()) {
        <mat-progress-bar mode="indeterminate" data-testid="asset-list-loading" />
      }

      @if (!loading() && visibleRows().length === 0) {
        <app-empty-state
          message="No assets match the current filters."
          data-testid="asset-list-empty"
        />
      } @else {
        <mat-card>
          <table
            mat-table
            class="assets__table"
            data-testid="asset-list-table"
            [dataSource]="visibleRows()"
          >
            <ng-container matColumnDef="tag">
              <th mat-header-cell *matHeaderCellDef>Tag</th>
              <td mat-cell *matCellDef="let row" class="assets__tag">{{ row.tag }}</td>
            </ng-container>

            <ng-container matColumnDef="name">
              <th mat-header-cell *matHeaderCellDef>Name</th>
              <td mat-cell *matCellDef="let row">{{ row.name }}</td>
            </ng-container>

            <ng-container matColumnDef="status">
              <th mat-header-cell *matHeaderCellDef>Status</th>
              <td mat-cell *matCellDef="let row">
                <app-status-chip [status]="row.status" />
              </td>
            </ng-container>

            <ng-container matColumnDef="actions">
              <th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let row">
                <a mat-button [routerLink]="['/assets', row.id]" data-testid="asset-view-link">
                  View
                </a>
              </td>
            </ng-container>

            <tr mat-header-row *matHeaderRowDef="columns"></tr>
            <tr mat-row *matRowDef="let row; columns: columns"></tr>
          </table>
        </mat-card>

        <mat-paginator
          class="assets__paginator"
          data-testid="asset-list-paginator"
          [length]="totalCount()"
          [pageSize]="pageSize()"
          [pageSizeOptions]="[10, 25, 50, 100]"
          (page)="onPageChange($event)"
        />
      }
    </section>
  `,
  styles: [
    `
      .assets {
        display: flex;
        flex-direction: column;
        gap: 1rem;
      }
      .assets__title {
        margin: 0;
        font: var(--mat-sys-headline-medium);
      }
      .assets__filters-row {
        display: flex;
        flex-wrap: wrap;
        gap: 1rem;
      }
      .assets__filter {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
      }
      .assets__filter-label {
        font: var(--mat-sys-label-large);
      }
      .assets__select,
      .assets__input {
        padding: 0.375rem 0.5rem;
        border: 1px solid var(--mat-sys-outline);
        border-radius: 0.25rem;
        background: var(--mat-sys-surface);
        color: inherit;
        font: inherit;
      }
      .assets__table {
        width: 100%;
      }
      .assets__tag {
        font-family: ui-monospace, monospace;
      }
    `,
  ],
})
export class AssetListComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  /** The table columns, in display order. */
  readonly columns = ['tag', 'name', 'status', 'actions'];

  /** Every `AssetStatus` value, for the status filter. */
  readonly statuses: readonly AssetStatus[] = [
    'Available',
    'Assigned',
    'UnderMaintenance',
    'Retired',
    'Disposed',
  ];

  /** True while a request is in flight. */
  readonly loading = signal(false);

  /** The server-paged rows currently on screen. */
  readonly rows = signal<readonly AssetDto[]>([]);

  /** The total number of rows matching the server-side filters. */
  readonly totalCount = signal(0);

  /** The current 1-based page number. */
  readonly pageNumber = signal(1);

  /** The current page size. */
  readonly pageSize = signal(10);

  /** The server-side status filter, or `''` for all statuses. */
  readonly statusFilter = signal<'' | AssetStatus>('');

  /** The client-side name/tag search term. */
  readonly search = signal('');

  /** The categories, used to resolve category names. */
  readonly categories = signal<readonly CategoryDto[]>([]);

  /**
   * The rows after the client-side search filter.
   *
   * The backend has no name/tag filter yet, so the search narrows the
   * current page only. When server-side search lands, this becomes the
   * request parameters instead.
   */
  readonly visibleRows = computed<readonly AssetDto[]>(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) {
      return this.rows();
    }
    return this.rows().filter(
      (row) =>
        row.tag.toLowerCase().includes(term) || row.name.toLowerCase().includes(term),
    );
  });

  ngOnInit(): void {
    this.load();
    this.api.getCategories().subscribe({
      next: (categories) => this.categories.set(categories),
      error: () => this.categories.set([]),
    });
  }

  /** Reloads the current page from the API. */
  load(): void {
    this.loading.set(true);
    const status = this.statusFilter();

    this.api
      .getAssets({
        pageNumber: this.pageNumber(),
        pageSize: this.pageSize(),
        ...(status ? { status } : {}),
      })
      .subscribe({
        next: (result) => {
          this.rows.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: () => {
          this.rows.set([]);
          this.totalCount.set(0);
          this.loading.set(false);
        },
      });
  }

  /** Handles a status-filter change. */
  onStatusChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.statusFilter.set(value === '' ? '' : (value as AssetStatus));
    this.pageNumber.set(1);
    this.load();
  }

  /** Handles a search-term change. Client-side only — no reload. */
  onSearchChange(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  /** Handles a paginator change — reloads the requested page. */
  onPageChange(event: PageEvent): void {
    this.pageNumber.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  /** The resolved category name for an asset, or an em dash. */
  categoryName(asset: AssetDto): string {
    return this.categories().find((c) => c.id === asset.categoryId)?.name ?? '—';
  }
}
