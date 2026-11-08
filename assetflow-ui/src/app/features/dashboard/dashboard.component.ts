import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { ChartData, ChartOptions } from 'chart.js';
import { BaseChartDirective, provideCharts, withDefaultRegisterables } from 'ng2-charts';

import { ApiService } from '../../core/api/api.service';
import {
  AssetsByStatusReport,
  AssignmentsByDepartmentReport,
  DashboardSummary,
  WarrantyExpiringReport,
} from '../../core/api/types';
import { AuthService } from '../../core/auth/auth.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { hasAnyRole } from '../../shared/models/role';

/**
 * Dashboard landing page.
 *
 * Loads the summary plus the three reports the dashboard widgets are
 * built from and renders four summary cards, a doughnut chart, a bar
 * chart, and the warranty-expiring table.
 *
 * The data lives in component signals rather than the NgRx store: the
 * store only holds the empty root slice today, and `@ngrx/effects` is
 * not installed, so effects-style loading is not available. The
 * observable behaviour is identical — one request per widget, applied
 * to a signal when the response arrives.
 */
@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DecimalPipe, MatCardModule, MatTableModule, BaseChartDirective, EmptyStateComponent],
  providers: [provideCharts(withDefaultRegisterables())],
  template: `
    <section class="dashboard">
      <header class="dashboard__header">
        <h1 class="dashboard__title">Dashboard</h1>
        <span class="dashboard__scope" data-testid="dashboard-scope-label">
          Scope: {{ summary()?.scope ?? '—' }}
        </span>
      </header>

      @if (summary()?.scope === 'team' || summary()?.scope === 'self') {
        <p class="dashboard__scope-note" data-testid="dashboard-scope-note">
          Scoped to {{ summary()?.scope === 'team' ? 'your team' : 'your assignments' }} — assets
          currently held by the people in scope. Unassigned inventory isn't counted.
        </p>
      }

      @if (summary(); as s) {
        @if (s.scope === 'unknown') {
          <div class="dashboard__placeholder" data-testid="dashboard-unknown-placeholder">
            <h2 class="dashboard__placeholder-title">Nothing to summarise yet</h2>
            <p class="dashboard__placeholder-copy">
              Your account is not linked to an employee record, so there is no dashboard
              scope to report on. Ask an administrator to link your account.
            </p>
          </div>
        } @else {
          <div class="dashboard__cards">
            <mat-card class="summary-card" data-testid="dashboard-summary-card-total">
              <mat-card-header>
                <mat-card-title>Total assets</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <span class="summary-card__value">{{ s.totalAssets | number }}</span>
              </mat-card-content>
            </mat-card>

            <mat-card class="summary-card" data-testid="dashboard-summary-card-available">
              <mat-card-header>
                <mat-card-title>Available</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <span class="summary-card__value">{{ s.availableAssets | number }}</span>
              </mat-card-content>
            </mat-card>

            <mat-card class="summary-card" data-testid="dashboard-summary-card-assigned">
              <mat-card-header>
                <mat-card-title>Assigned</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <span class="summary-card__value">{{ s.assignedAssets | number }}</span>
              </mat-card-content>
            </mat-card>

            <mat-card class="summary-card" data-testid="dashboard-summary-card-under-maintenance">
              <mat-card-header>
                <mat-card-title>Under maintenance</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <span class="summary-card__value">{{ s.underMaintenanceAssets | number }}</span>
              </mat-card-content>
            </mat-card>
          </div>
        }
      }

      @if (canViewReports()) {
        @if (assetsByStatusLoaded() && assetsByStatusRows().length === 0) {
          <app-empty-state message="There are no assets to report on yet." />
        } @else {
          <div class="dashboard__charts">
            <mat-card class="chart-card">
              <mat-card-header>
                <mat-card-title>Assets by status</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <div class="chart-card__canvas">
                  <canvas
                    baseChart
                    type="doughnut"
                    data-testid="dashboard-chart-assets-by-status"
                    [data]="assetsByStatusChart()"
                    [options]="doughnutOptions"
                  ></canvas>
                </div>
              </mat-card-content>
            </mat-card>

            <mat-card class="chart-card">
              <mat-card-header>
                <mat-card-title>Assignments by department</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <div class="chart-card__canvas">
                  <canvas
                    baseChart
                    type="bar"
                    data-testid="dashboard-chart-assignments-by-department"
                    [data]="assignmentsByDepartmentChart()"
                    [options]="barOptions"
                  ></canvas>
                </div>
              </mat-card-content>
            </mat-card>
          </div>
        }

        <mat-card class="warranty-card">
          <mat-card-header>
            <mat-card-title>Warranty expiring</mat-card-title>
          </mat-card-header>
          <mat-card-content>
            <table
              mat-table
              class="warranty-table"
              data-testid="dashboard-warranty-table"
              [dataSource]="warrantyRows()"
            >
              <ng-container matColumnDef="tag">
                <th mat-header-cell *matHeaderCellDef>Tag</th>
                <td mat-cell *matCellDef="let row" class="warranty-table__tag">{{ row.assetTag }}</td>
              </ng-container>

              <ng-container matColumnDef="name">
                <th mat-header-cell *matHeaderCellDef>Name</th>
                <td mat-cell *matCellDef="let row">{{ row.assetName }}</td>
              </ng-container>

              <ng-container matColumnDef="expiry">
                <th mat-header-cell *matHeaderCellDef>Warranty expiry</th>
                <td mat-cell *matCellDef="let row">{{ row.warrantyExpiry }}</td>
              </ng-container>

              <ng-container matColumnDef="days">
                <th mat-header-cell *matHeaderCellDef>Days remaining</th>
                <td mat-cell *matCellDef="let row">{{ row.daysUntilExpiry }}</td>
              </ng-container>

              <tr mat-header-row *matHeaderRowDef="warrantyColumns"></tr>
              <tr mat-row *matRowDef="let row; columns: warrantyColumns"></tr>
            </table>
          </mat-card-content>
        </mat-card>
      }
    </section>
  `,
  styles: `
    .dashboard {
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
      padding: 1.5rem;
    }

    .dashboard__header {
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      gap: 1rem;
      flex-wrap: wrap;
    }

    .dashboard__title {
      margin: 0;
      font: var(--mat-sys-title-large);
    }

    .dashboard__scope {
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-label-large);
    }

    .dashboard__scope-note {
      margin: -0.75rem 0 0;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }

    .dashboard__cards {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(12rem, 1fr));
      gap: 1rem;
    }

    .summary-card__value {
      font: var(--mat-sys-display-small);
    }

    .dashboard__placeholder {
      padding: 2rem;
      border: 1px dashed var(--mat-sys-outline);
      border-radius: 0.5rem;
      text-align: center;
    }

    .dashboard__placeholder-title {
      margin: 0 0 0.5rem;
      font: var(--mat-sys-title-medium);
    }

    .dashboard__placeholder-copy {
      margin: 0;
      color: var(--mat-sys-on-surface-variant);
    }

    .dashboard__charts {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(20rem, 1fr));
      gap: 1rem;
    }

    .chart-card__canvas {
      position: relative;
      height: 18rem;
    }

    .warranty-table {
      width: 100%;
    }

    .warranty-table__tag {
      font-family: ui-monospace, monospace;
    }
  `,
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  /**
   * `true` when the signed-in user may read the org-wide report
   * endpoints.
   *
   * `ReportsController` is gated by the `AdminOrAuditor` policy, so
   * calling `/api/reports/*` as an Employee or Manager returns 403 for
   * every widget. Previously the dashboard fired those three requests
   * unconditionally and swallowed the failures into empty arrays — which
   * also produced three "You don't have access to this resource."
   * snackbars per visit. Now the requests are only made when the caller
   * is allowed to make them.
   *
   * The summary cards are unaffected: `/api/dashboard/summary` is open to
   * any authenticated user and is role-scoped server-side.
   */
  readonly canViewReports = computed(() => {
    const roles = this.auth.currentUser()?.roles ?? [];
    return hasAnyRole(roles, ['Admin', 'Auditor']);
  });

  /** The dashboard summary, or null until the response arrives. */
  readonly summary = signal<DashboardSummary | null>(null);

  /** One row per asset status. */
  readonly assetsByStatusRows = signal<readonly { status: string; count: number }[]>([]);

  /** True once the assets-by-status response has been applied. */
  readonly assetsByStatusLoaded = signal(false);

  /** One row per department. */
  readonly assignmentsByDepartmentRows = signal<
    readonly {
      departmentId: string;
      departmentName: string;
      activeAssignments: number;
      headcount: number;
    }[]
  >([]);

  /** Assets whose warranty runs out soon. */
  readonly warrantyRows = signal<
    readonly {
      assetId: string;
      assetTag: string;
      assetName: string;
      warrantyExpiry: string;
      daysUntilExpiry: number;
    }[]
  >([]);

  /**
   * The columns rendered by the warranty table.
   *
   * Angular Material's `matRowDef` / `matHeaderRowDef` expect an ARRAY
   * of column ids, one per `matColumnDef`. A space-delimited string
   * makes Material iterate the string's characters, which surfaces as
   * `NG0901: Cannot find a differ supporting object ... of type 'string'`.
   */
  readonly warrantyColumns = ['tag', 'name', 'expiry', 'days'];

  readonly doughnutOptions: ChartOptions<'doughnut'> = {
    responsive: true,
    maintainAspectRatio: false,
  };

  readonly barOptions: ChartOptions<'bar'> = {
    responsive: true,
    maintainAspectRatio: false,
  };

  /** Chart data for the assets-by-status doughnut. */
  readonly assetsByStatusChart = computed<ChartData<'doughnut'>>(() => {
    const rows = this.assetsByStatusRows();
    return {
      labels: rows.map((row) => row.status),
      datasets: [{ data: rows.map((row) => row.count) }],
    };
  });

  /** Chart data for the assignments-by-department bar chart. */
  readonly assignmentsByDepartmentChart = computed<ChartData<'bar'>>(() => {
    const rows = this.assignmentsByDepartmentRows();
    return {
      labels: rows.map((row) => row.departmentName),
      datasets: [{ data: rows.map((row) => row.activeAssignments) }],
    };
  });

  ngOnInit(): void {
    this.loadSummary();

    // The three org-wide reports are Admin/Auditor-only. Skip them
    // entirely for other roles rather than firing requests that would
    // 403 and render empty charts.
    if (this.canViewReports()) {
      this.loadAssetsByStatus();
      this.loadAssignmentsByDepartment();
      this.loadWarrantyExpiring();
    }
  }

  private loadSummary(): void {
    this.api.getDashboardSummary().subscribe({
      next: (summary) => this.summary.set(summary),
      error: () => this.summary.set(null),
    });
  }

  private loadAssetsByStatus(): void {
    this.api.getAssetsByStatusReport().subscribe({
      next: (report: AssetsByStatusReport) => {
        this.assetsByStatusRows.set(report.rows);
        this.assetsByStatusLoaded.set(true);
      },
      error: () => {
        this.assetsByStatusRows.set([]);
        this.assetsByStatusLoaded.set(true);
      },
    });
  }

  private loadAssignmentsByDepartment(): void {
    this.api.getAssignmentsByDepartmentReport().subscribe({
      next: (report: AssignmentsByDepartmentReport) =>
        this.assignmentsByDepartmentRows.set(report.rows),
      error: () => this.assignmentsByDepartmentRows.set([]),
    });
  }

  private loadWarrantyExpiring(): void {
    this.api.getWarrantyExpiringReport().subscribe({
      next: (report: WarrantyExpiringReport) => this.warrantyRows.set(report.rows),
      error: () => this.warrantyRows.set([]),
    });
  }
}
