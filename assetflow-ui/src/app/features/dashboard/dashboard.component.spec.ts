import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideStore } from '@ngrx/store';
import { DashboardComponent } from './dashboard.component';
import { CurrentUser, DashboardSummary, Role } from '../../core/api/types';
import { AuthService } from '../../core/auth/auth.service';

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
 *   - The three org-wide report widgets are Admin/Auditor-only: the
 *     `ReportsController` endpoint is gated by the `AdminOrAuditor`
 *     policy, so for any other role the dashboard must NOT request
 *     them (otherwise every visit fires three 403s) and must not
 *     render them.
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

  /** Builds a stubbed AuthService exposing the given roles. */
  function authServiceStubFor(roles: readonly Role[]) {
    const user: CurrentUser = {
      userId: 'user-1',
      email: 'user@example.com',
      roles,
      accessTokenExpiresAtEpochMs: Date.now() + 15 * 60 * 1000,
    };
    return {
      currentUser: () => user,
      isAuthenticated: () => true,
      isAdmin: () => roles.includes('Admin'),
      isManager: () => roles.includes('Manager'),
      accessToken: () => 'access-token',
    };
  }

  /**
   * Configures the TestBed with the component and a stubbed AuthService
   * holding the given roles. Must be called before creating the fixture.
   */
  async function setupWithRoles(roles: readonly Role[]) {
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideStore({}),
        { provide: AuthService, useValue: authServiceStubFor(roles) },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    httpTesting = TestBed.inject(HttpTestingController);
  }

  beforeEach(async () => {
    // Default: Admin sees every widget.
    await setupWithRoles(['Admin']);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  /** Flushes the summary only — for roles that can't read the reports. */
  function flushSummaryOnly(summary: DashboardSummary) {
    fixture.detectChanges();
    httpTesting.expectOne('/api/dashboard/summary').flush(summary);
  }

  /** Flushes the summary plus all three org-wide reports. */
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

  // ---------- Role gating for the org-wide report widgets ----------

  describe('role gating', () => {
    it('requests the org-wide reports for an Admin', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Admin']);

      fixture.detectChanges();
      httpTesting.expectOne('/api/dashboard/summary').flush(summaryAll);
      httpTesting.expectOne('/api/reports/assets-by-status');
      httpTesting.expectOne('/api/reports/assignments-by-department');
      httpTesting.expectOne((req) => req.url === '/api/reports/warranty-expiring');
    });

    it('requests the org-wide reports for an Auditor', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Auditor']);

      fixture.detectChanges();
      httpTesting.expectOne('/api/dashboard/summary').flush(summaryAll);
      httpTesting.expectOne('/api/reports/assets-by-status');
      httpTesting.expectOne('/api/reports/assignments-by-department');
      httpTesting.expectOne((req) => req.url === '/api/reports/warranty-expiring');
    });

    it('does not request the org-wide reports for an Employee', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Employee']);

      fixture.detectChanges();
      httpTesting.expectOne('/api/dashboard/summary').flush(summaryAll);

      // The reports endpoint is Admin/Auditor-only — requesting it as an
      // Employee would 403 and produce a snackbar on every visit.
      httpTesting.expectNone('/api/reports/assets-by-status');
      httpTesting.expectNone('/api/reports/assignments-by-department');
      httpTesting.expectNone((req) => req.url === '/api/reports/warranty-expiring');
    });

    it('does not request the org-wide reports for a Manager', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Manager']);

      fixture.detectChanges();
      httpTesting.expectOne('/api/dashboard/summary').flush(summaryAll);

      httpTesting.expectNone('/api/reports/assets-by-status');
      httpTesting.expectNone('/api/reports/assignments-by-department');
      httpTesting.expectNone((req) => req.url === '/api/reports/warranty-expiring');
    });

    it('renders the summary cards but not the report widgets for an Employee', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Employee']);

      flushSummaryOnly(summaryAll);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      // The summary endpoint is open to every authenticated user and is
      // role-scoped server-side, so the cards still render.
      expect(compiled.querySelector('[data-testid="dashboard-summary-card-total"]')).toBeTruthy();

      // The report widgets are not rendered at all.
      expect(compiled.querySelector('[data-testid="dashboard-chart-assets-by-status"]')).toBeNull();
      expect(compiled.querySelector('[data-testid="dashboard-chart-assignments-by-department"]')).toBeNull();
      expect(compiled.querySelector('[data-testid="dashboard-warranty-table"]')).toBeNull();

      // And no misleading "no assets to report on" empty state.
      expect(compiled.querySelector('[data-testid="dashboard-empty-state"]')).toBeNull();
    });
  });

  // ---------- Scoped-view explanatory note ----------

  describe('scope note', () => {
    it('explains the scoped counts for a self-scoped view', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Employee']);

      flushSummaryOnly({ ...summaryAll, scope: 'self' });
      fixture.detectChanges();

      const note = fixture.nativeElement.querySelector('[data-testid="dashboard-scope-note"]');
      expect(note).toBeTruthy();
      expect(note.textContent).toContain('your assignments');
      // The point of the note: unassigned inventory isn't counted.
      expect(note.textContent).toContain("isn't counted");
    });

    it('explains the scoped counts for a team-scoped view', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Manager']);

      flushSummaryOnly({ ...summaryAll, scope: 'team' });
      fixture.detectChanges();

      const note = fixture.nativeElement.querySelector('[data-testid="dashboard-scope-note"]');
      expect(note).toBeTruthy();
      expect(note.textContent).toContain('your team');
    });

    it('does not show the note for an org-wide view', async () => {
      TestBed.resetTestingModule();
      await setupWithRoles(['Admin']);

      flushAll(summaryAll);
      fixture.detectChanges();

      const note = fixture.nativeElement.querySelector('[data-testid="dashboard-scope-note"]');
      expect(note).toBeNull();
    });
  });
});
