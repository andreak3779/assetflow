import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideStore } from '@ngrx/store';
import { DashboardComponent } from './dashboard.component';
import { DashboardSummary } from '../../core/api/types';

/**
 * DashboardComponent contract:
 *   - On mount, dispatches LoadSummary + LoadAssetsByStatus +
 *     LoadAssignmentsByDepartment + LoadWarrantyExpiring.
 *   - Renders 4 summary cards (Total / Available / Assigned /
 *     UnderMaintenance) populated from DashboardSummary.
 *   - Renders a doughnut chart bound to the assets-by-status rows.
 *   - Renders a bar chart bound to the assignments-by-department rows.
 *   - Renders a warranty-expiring table.
 *   - When summary.scope === 'unknown', renders a placeholder card
 *     with the "no link" copy (not a chart).
 *   - Shows an empty-state component when each list returns zero rows.
 */

describe('DashboardComponent', () => {
  let fixture: ComponentFixture<DashboardComponent>;
  let component: DashboardComponent;
  let httpTesting: HttpTestingController;

  const summaryAll: DashboardSummary = {
    totalAssets: 10,
    availableAssets: 5,
    assignedAssets: 3,
    underMaintenanceAssets: 2,
    activeIssues: 1,
    activeAssignments: 3,
    scope: 'all',
  };

  const summaryUnknown: DashboardSummary = {
    totalAssets: 0,
    availableAssets: 0,
    assignedAssets: 0,
    underMaintenanceAssets: 0,
    activeIssues: 0,
    activeAssignments: 0,
    scope: 'unknown',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideStore({}),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  function flushAll(summary: DashboardSummary) {
    fixture.detectChanges();
    httpTesting.expectOne('/api/dashboard/summary').flush(summary);
    httpTesting.expectOne('/api/reports/assets-by-status').flush({
      rows: [
        { status: 'Available', count: summary.availableAssets },
        { status: 'Assigned', count: summary.assignedAssets },
        { status: 'UnderMaintenance', count: summary.underMaintenanceAssets },
      ],
    });
    httpTesting.expectOne('/api/reports/assignments-by-department').flush({
      rows: [
        { departmentId: 'd1', departmentName: 'Eng', activeAssignments: 2, headcount: 5 },
      ],
    });
    httpTesting.expectOne((req) => req.url === '/api/reports/warranty-expiring').flush({
      withinDays: 30,
      rows: [
        { assetId: 'a1', assetTag: 'AST-00001', assetName: 'Laptop 1', warrantyExpiry: '2026-12-01', daysUntilExpiry: 10 },
      ],
    });
  }

  it('renders 4 summary cards with the correct counts (scope = all)', () => {
    flushAll(summaryAll);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const totalCard = compiled.querySelector('[data-testid="dashboard-summary-card-total"]');
    expect(totalCard?.textContent).toContain('10');
    const availableCard = compiled.querySelector('[data-testid="dashboard-summary-card-available"]');
    expect(availableCard?.textContent).toContain('5');
  });

  it('renders the scope label in the page header', () => {
    flushAll(summaryAll);
    fixture.detectChanges();

    const header = fixture.nativeElement.querySelector('[data-testid="dashboard-scope-label"]');
    expect(header?.textContent).toContain('all');
  });

  it('renders the placeholder card when scope is "unknown"', () => {
    flushAll(summaryUnknown);
    fixture.detectChanges();

    const placeholder = fixture.nativeElement.querySelector(
      '[data-testid="dashboard-unknown-placeholder"]',
    );
    expect(placeholder).toBeTruthy();
    // No summary cards when scope is unknown — handler returns zeros
    // and the UI shouldn't pretend they're real.
    const totalCard = fixture.nativeElement.querySelector(
      '[data-testid="dashboard-summary-card-total"]',
    );
    expect(totalCard).toBeNull();
  });

  it('renders the assets-by-status doughnut chart', () => {
    flushAll(summaryAll);
    fixture.detectChanges();

    const chart = fixture.nativeElement.querySelector(
      '[data-testid="dashboard-chart-assets-by-status"]',
    );
    expect(chart).toBeTruthy();
  });

  it('renders the assignments-by-department bar chart', () => {
    flushAll(summaryAll);
    fixture.detectChanges();

    const chart = fixture.nativeElement.querySelector(
      '[data-testid="dashboard-chart-assignments-by-department"]',
    );
    expect(chart).toBeTruthy();
  });

  it('renders the warranty-expiring table', () => {
    flushAll(summaryAll);
    fixture.detectChanges();

    const table = fixture.nativeElement.querySelector(
      '[data-testid="dashboard-warranty-table"]',
    );
    expect(table).toBeTruthy();
    expect(table?.textContent).toContain('AST-00001');
    expect(table?.textContent).toContain('10'); // daysUntilExpiry
  });

  it('shows the empty-state component when assets-by-status returns zero rows', () => {
    fixture.detectChanges();
    httpTesting.expectOne('/api/dashboard/summary').flush(summaryAll);
    httpTesting.expectOne('/api/reports/assets-by-status').flush({ rows: [] });
    httpTesting.expectOne('/api/reports/assignments-by-department').flush({ rows: [] });
    httpTesting.expectOne((req) => req.url === '/api/reports/warranty-expiring').flush({
      withinDays: 30,
      rows: [],
    });
    fixture.detectChanges();

    const empty = fixture.nativeElement.querySelector('[data-testid="dashboard-empty-state"]');
    expect(empty).toBeTruthy();
  });
});
