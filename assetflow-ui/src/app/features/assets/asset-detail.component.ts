import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { ApiService } from '../../core/api/api.service';
import { AssetDetailDto, CategoryDto, VendorDto } from '../../core/api/types';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { RelativeDatePipe } from '../../shared/pipes/relative-date.pipe';
import { StatusChipComponent } from '../../shared/components/status-chip.component';

/**
 * Asset detail — one asset's descriptive fields plus its assignment
 * history.
 *
 * The backend returns the active assignment and the five most recent
 * assignments on the same payload (`AssetDetailDto`), so the page
 * loads in one round-trip.
 */
@Component({
  selector: 'app-asset-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatDividerModule,
    MatProgressBarModule,
    RouterLink,
    EmptyStateComponent,
    RelativeDatePipe,
    StatusChipComponent,
  ],
  template: `
    <section class="asset-detail">
      <header class="asset-detail__header">
        <a mat-button routerLink="/assets" data-testid="asset-detail-back">&larr; Back</a>
        <h1 class="asset-detail__title" data-testid="asset-detail-title">
          {{ asset()?.tag ?? '—' }} · {{ asset()?.name ?? '' }}
        </h1>
        @if (asset(); as a) {
          <app-status-chip [status]="a.status" />
        }
      </header>

      @if (loading()) {
        <mat-progress-bar mode="indeterminate" data-testid="asset-detail-loading" />
      }

      @if (!loading() && !asset()) {
        <app-empty-state
          message="That asset could not be loaded."
          data-testid="asset-detail-empty"
        />
      }

      @if (asset(); as a) {
        <mat-card class="asset-detail__card">
          <mat-card-content>
            <dl class="asset-detail__list">
              <dt>Tag</dt>
              <dd class="asset-detail__tag">{{ a.tag }}</dd>

              <dt>Name</dt>
              <dd>{{ a.name }}</dd>

              <dt>Status</dt>
              <dd><app-status-chip [status]="a.status" /></dd>

              <dt>Category</dt>
              <dd>{{ categoryName(a.categoryId) }}</dd>

              <dt>Vendor</dt>
              <dd>{{ vendorName(a.vendorId) }}</dd>

              <dt>Serial number</dt>
              <dd>{{ a.serialNumber ?? '—' }}</dd>

              <dt>Model</dt>
              <dd>{{ a.model ?? '—' }}</dd>

              <dt>Description</dt>
              <dd>{{ a.description ?? '—' }}</dd>

              <dt>Purchase date</dt>
              <dd>{{ a.purchaseDate ? (a.purchaseDate | date: 'mediumDate') : '—' }}</dd>

              <dt>Purchase cost</dt>
              <dd>{{ a.purchaseCost != null ? (a.purchaseCost | currency: 'USD') : '—' }}</dd>

              <dt>Warranty until</dt>
              <dd>
                @if (a.warrantyExpiry) {
                  {{ a.warrantyExpiry }} ({{ a.warrantyExpiry | relativeDate }})
                } @else {
                  —
                }
              </dd>

              <dt>Notes</dt>
              <dd>{{ a.notes ?? '—' }}</dd>
            </dl>
          </mat-card-content>
        </mat-card>

        <mat-card class="asset-detail__card">
          <mat-card-header>
            <mat-card-title>Assignments</mat-card-title>
          </mat-card-header>
          <mat-card-content>
            @if (a.activeAssignment; as assignment) {
              <p data-testid="asset-detail-active-assignment">
                Currently assigned (since {{ assignment.assignedAt | relativeDate }}).
              </p>
            } @else {
              <p data-testid="asset-detail-no-active-assignment">Not currently assigned.</p>
            }

            @if (a.recentAssignments.length > 0) {
              <ul class="asset-detail__history">
                @for (assignment of a.recentAssignments; track assignment.id) {
                  <li class="asset-detail__history-item">
                    <span class="asset-detail__history-date">
                      {{ assignment.assignedAt | relativeDate }}
                    </span>
                    <span>
                      @if (assignment.returnedAt) {
                        Returned {{ assignment.returnedAt | relativeDate }}
                      } @else {
                        Active
                      }
                    </span>
                  </li>
                }
              </ul>
            } @else {
              <p>No assignment history yet.</p>
            }
          </mat-card-content>
        </mat-card>
      }
    </section>
  `,
  styles: [
    `
      .asset-detail {
        display: flex;
        flex-direction: column;
        gap: 1rem;
      }
      .asset-detail__header {
        display: flex;
        align-items: center;
        gap: 0.75rem;
        flex-wrap: wrap;
      }
      .asset-detail__title {
        margin: 0;
        font: var(--mat-sys-headline-small);
      }
      .asset-detail__card {
        align-self: flex-start;
        width: 100%;
      }
      .asset-detail__list {
        display: grid;
        grid-template-columns: minmax(8rem, max-content) 1fr;
        gap: 0.5rem 1.5rem;
        margin: 0;
      }
      .asset-detail__list dt {
        font: var(--mat-sys-label-large);
        color: var(--mat-sys-on-surface-variant);
      }
      .asset-detail__list dd {
        margin: 0;
      }
      .asset-detail__tag {
        font-family: ui-monospace, monospace;
      }
      .asset-detail__history {
        list-style: none;
        margin: 0.5rem 0 0;
        padding: 0;
      }
      .asset-detail__history-item {
        display: flex;
        gap: 1rem;
        padding: 0.25rem 0;
      }
      .asset-detail__history-date {
        min-width: 8rem;
        color: var(--mat-sys-on-surface-variant);
      }
    `,
  ],
})
export class AssetDetailComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  /** The loaded asset, or `null` while loading / on failure. */
  readonly asset = signal<AssetDetailDto | null>(null);

  /** True while the asset request is in flight. */
  readonly loading = signal(false);

  /** The categories, used to resolve the category name. */
  readonly categories = signal<readonly CategoryDto[]>([]);

  /** The vendors, used to resolve the vendor name. */
  readonly vendors = signal<readonly VendorDto[]>([]);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      void this.router.navigate(['/assets']);
      return;
    }

    this.loading.set(true);
    this.api.getAsset(id).subscribe({
      next: (asset) => {
        this.asset.set(asset);
        this.loading.set(false);
      },
      error: () => {
        this.asset.set(null);
        this.loading.set(false);
      },
    });

    this.api.getCategories().subscribe({
      next: (categories) => this.categories.set(categories),
      error: () => this.categories.set([]),
    });

    this.api.getVendors().subscribe({
      next: (vendors) => this.vendors.set(vendors),
      error: () => this.vendors.set([]),
    });
  }

  /** The resolved category name, or an em dash. */
  categoryName(categoryId: string): string {
    return this.categories().find((c) => c.id === categoryId)?.name ?? '—';
  }

  /** The resolved vendor name, or an em dash. */
  vendorName(vendorId: string | null): string {
    if (!vendorId) {
      return '—';
    }
    return this.vendors().find((v) => v.id === vendorId)?.name ?? '—';
  }
}
