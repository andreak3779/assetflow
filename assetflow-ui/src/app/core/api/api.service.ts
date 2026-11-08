import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import {
  AssetAssignmentDto,
  AssetDetailDto,
  AssetDto,
  AssetIssueDto,
  AssetListQuery,
  AssetsByStatusReport,
  AssignmentsByDepartmentReport,
  AssignAssetRequest,
  AssignAssetResponse,
  CategoryDto,
  CompleteMaintenanceRequest,
  CreateAssetDto,
  CreateAssetIssueRequest,
  CreateEmployeeRequest,
  CreateMaintenanceRecordRequest,
  DashboardSummary,
  DepartmentDto,
  EmployeeDto,
  IssueListQuery,
  LoginRequest,
  LoginResult,
  PagedResult,
  RefreshTokenRequest,
  ReturnAssetResponse,
  UpdateAssetRequest,
  UpdateIssueStatusRequest,
  UpdateMaintenanceRecordRequest,
  VendorDto,
  WarrantyExpiringReport,
} from './types';

/**
 * Thin HTTP client over the AssetFlow API.
 *
 * Every URL is relative (`/api/...`) so the Angular dev-server proxy
 * forwards it to the backend and the request URLs stay stable under
 * `HttpTestingController`.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  // ---------- AUTH ----------

  /** POST /api/auth/login */
  login(email: string, password: string): Observable<LoginResult> {
    const body: LoginRequest = { email, password };
    return this.http.post<LoginResult>('/api/auth/login', body);
  }

  /** POST /api/auth/refresh */
  refresh(refreshToken: string): Observable<LoginResult> {
    const body: RefreshTokenRequest = { refreshToken };
    return this.http.post<LoginResult>('/api/auth/refresh', body);
  }

  // ---------- ASSETS ----------

  /** GET /api/assets — paged, optionally filtered. */
  getAssets(query?: AssetListQuery): Observable<PagedResult<AssetDto>> {
    const params = this.buildParams({
      pageNumber: query?.pageNumber,
      pageSize: query?.pageSize,
      status: query?.status,
      categoryId: query?.categoryId,
    });
    return this.http.get<PagedResult<AssetDto>>('/api/assets', { params });
  }

  /** GET /api/assets/{id} */
  getAsset(id: string): Observable<AssetDetailDto> {
    return this.http.get<AssetDetailDto>(`/api/assets/${id}`);
  }

  /**
   * POST /api/assets — the body is wrapped in `dto` because the backend
   * binds `[FromBody] CreateAssetCommand command`.
   */
  createAsset(dto: CreateAssetDto): Observable<AssetDetailDto> {
    return this.http.post<AssetDetailDto>('/api/assets', { dto });
  }

  /** PUT /api/assets/{id} — the body is flat and repeats the asset id. */
  updateAsset(id: string, request: UpdateAssetRequest): Observable<void> {
    return this.http.put<void>(`/api/assets/${id}`, request);
  }

  /** POST /api/assets/{id}/assign */
  assignAsset(id: string, request: AssignAssetRequest): Observable<AssignAssetResponse> {
    return this.http.post<AssignAssetResponse>(`/api/assets/${id}/assign`, request);
  }

  /** POST /api/assets/{id}/return */
  returnAsset(id: string): Observable<ReturnAssetResponse> {
    return this.http.post<ReturnAssetResponse>(`/api/assets/${id}/return`, {});
  }

  // ---------- LOOKUPS ----------

  /** GET /api/vendors */
  getVendors(): Observable<VendorDto[]> {
    return this.http.get<VendorDto[]>('/api/vendors');
  }

  /** GET /api/categories */
  getCategories(): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>('/api/categories');
  }

  /** GET /api/departments */
  getDepartments(): Observable<DepartmentDto[]> {
    return this.http.get<DepartmentDto[]>('/api/departments');
  }

  /** GET /api/employees */
  getEmployees(): Observable<EmployeeDto[]> {
    return this.http.get<EmployeeDto[]>('/api/employees');
  }

  // ---------- DASHBOARD + REPORTS ----------

  /** GET /api/dashboard/summary */
  getDashboardSummary(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>('/api/dashboard/summary');
  }

  /** GET /api/reports/assets-by-status */
  getAssetsByStatusReport(): Observable<AssetsByStatusReport> {
    return this.http.get<AssetsByStatusReport>('/api/reports/assets-by-status');
  }

  /** GET /api/reports/warranty-expiring */
  getWarrantyExpiringReport(withinDays?: number): Observable<WarrantyExpiringReport> {
    const params = this.buildParams({ withinDays });
    return this.http.get<WarrantyExpiringReport>('/api/reports/warranty-expiring', { params });
  }

  /** GET /api/reports/assignments-by-department */
  getAssignmentsByDepartmentReport(): Observable<AssignmentsByDepartmentReport> {
    return this.http.get<AssignmentsByDepartmentReport>('/api/reports/assignments-by-department');
  }

  // ---------- ASSIGNMENTS ----------

  /** GET /api/assignments/my */
  getMyAssignments(): Observable<AssetAssignmentDto[]> {
    return this.http.get<AssetAssignmentDto[]>('/api/assignments/my');
  }

  /** GET /api/assignments/team/{managerId} */
  getTeamAssignments(managerId: string): Observable<AssetAssignmentDto[]> {
    return this.http.get<AssetAssignmentDto[]>(`/api/assignments/team/${managerId}`);
  }

  /** GET /api/assignments — every active assignment. */
  getAllActiveAssignments(): Observable<AssetAssignmentDto[]> {
    return this.http.get<AssetAssignmentDto[]>('/api/assignments');
  }

  // ---------- ISSUES ----------

  /** GET /api/issues — paged, optionally filtered. */
  getIssues(query?: IssueListQuery): Observable<PagedResult<AssetIssueDto>> {
    const params = this.buildParams({
      pageNumber: query?.pageNumber,
      pageSize: query?.pageSize,
      status: query?.status,
      assetId: query?.assetId,
    });
    return this.http.get<PagedResult<AssetIssueDto>>('/api/issues', { params });
  }

  /** POST /api/issues — resolves to the new issue id. */
  createIssue(request: CreateAssetIssueRequest): Observable<string> {
    return this.http.post<string>('/api/issues', request);
  }

  /** POST /api/issues/{id}/status — resolves to the updated issue id. */
  updateIssueStatus(id: string, request: UpdateIssueStatusRequest): Observable<string> {
    return this.http.post<string>(`/api/issues/${id}/status`, request);
  }

  // ---------- MAINTENANCE ----------

  /** POST /api/maintenance — resolves to the new maintenance record id. */
  createMaintenance(request: CreateMaintenanceRecordRequest): Observable<string> {
    return this.http.post<string>('/api/maintenance', request);
  }

  /** PUT /api/maintenance/{id} */
  updateMaintenance(id: string, request: UpdateMaintenanceRecordRequest): Observable<void> {
    return this.http.put<void>(`/api/maintenance/${id}`, request);
  }

  /** POST /api/maintenance/{id}/complete — resolves to the record id. */
  completeMaintenance(id: string, request: CompleteMaintenanceRequest): Observable<string> {
    return this.http.post<string>(`/api/maintenance/${id}/complete`, request);
  }

  // ---------- EMPLOYEES ----------

  /** POST /api/employees — resolves to the new employee id. */
  createEmployee(request: CreateEmployeeRequest): Observable<string> {
    return this.http.post<string>('/api/employees', request);
  }

  /**
   * Builds query parameters, omitting every value the caller did not
   * supply so no `status=undefined` ever reaches the wire.
   */
  private buildParams(values: Readonly<Record<string, string | number | undefined>>): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values)) {
      if (value !== undefined && value !== null) {
        params = params.set(key, String(value));
      }
    }
    return params;
  }
}
