/**
 * TypeScript mirrors of every backend DTO consumed by the Angular UI.
 *
 * Source of truth on the wire: `src/AssetFlow.API/AssetFlow.API.http`
 * and the C# records under `src/AssetFlow.Application/Dtos/`.
 *
 * These are hand-maintained (no OpenAPI codegen). If the backend
 * changes a shape, update the matching type here in the same commit
 * and update any specs that reference the changed field.
 *
 * Convention: every field is `readonly`. Wire payloads are immutable
 * from the UI's perspective — mutations go through commands, not
 * direct assignment.
 */

// ---------- Enums (mirror of AssetFlow.Domain.Enums) ----------

export type AssetStatus =
  | 'Available'
  | 'Assigned'
  | 'UnderMaintenance'
  | 'Retired'
  | 'Disposed';

export type AssetIssueStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';

export type IssuePriority = 'Low' | 'Medium' | 'High' | 'Critical';

export type MaintenanceStatus =
  | 'Scheduled'
  | 'InProgress'
  | 'Completed'
  | 'Cancelled';

export type MaintenanceType = 'Repair' | 'Upgrade' | 'Inspection' | 'Replacement';

export type Role = 'Admin' | 'Manager' | 'Employee' | 'Auditor';

// ---------- Auth ----------

/** POST /api/auth/login body */
export interface LoginRequest {
  readonly email: string;
  readonly password: string;
}

/** POST /api/auth/refresh body */
export interface RefreshTokenRequest {
  readonly refreshToken: string;
}

/** POST /api/auth/login + /api/auth/refresh response */
export interface LoginResult {
  readonly accessToken: string;
  readonly refreshToken: string;
  /** ISO-8601 timestamp; AuthService uses this to decide when to refresh. */
  readonly accessTokenExpiresAt: string;
  readonly userId: string;
  readonly email: string;
  readonly roles: readonly Role[];
}

// ---------- User context (derived from LoginResult, persisted to NgRx) ----------

export interface CurrentUser {
  readonly userId: string;
  readonly email: string;
  readonly roles: readonly Role[];
  /** Epoch ms — derived from LoginResult.accessTokenExpiresAt for token-validity checks. */
  readonly accessTokenExpiresAtEpochMs: number;
}

// ---------- Lookup DTOs ----------

export interface VendorDto {
  readonly id: string;
  readonly name: string;
  readonly contactEmail: string;
  readonly phone: string;
}

export interface CategoryDto {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly isActive: boolean;
}

export interface DepartmentDto {
  readonly id: string;
  readonly name: string;
  readonly code: string;
  readonly managerId: string | null;
  readonly isActive: boolean;
}

export interface EmployeeDto {
  readonly id: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly email: string;
  readonly departmentId: string | null;
  readonly managerId: string | null;
  readonly isActive: boolean;
}

// ---------- Asset DTOs ----------

/** GET /api/assets response item */
export interface AssetDto {
  readonly id: string;
  readonly tag: string;
  readonly name: string;
  readonly status: AssetStatus;
  readonly categoryId: string;
  readonly vendorId: string | null;
}

/** GET /api/assets/{id} response */
export interface AssetDetailDto extends AssetDto {
  readonly serialNumber: string | null;
  readonly model: string | null;
  readonly description: string | null;
  readonly purchaseDate: string | null;       // ISO-8601 DateTimeOffset
  readonly purchaseCost: number | null;
  readonly warrantyExpiry: string | null;     // 'YYYY-MM-DD' (DateOnly)
  readonly notes: string | null;
  /** The currently-active assignment, or null when the asset is unassigned. */
  readonly activeAssignment: AssetAssignmentDto | null;
  /** Most-recent assignment history, capped at 5 server-side. */
  readonly recentAssignments: readonly AssetAssignmentDto[];
}

/**
 * The flat asset payload the backend's `CreateAssetDto` binds to.
 *
 * NOTE: this is NOT the HTTP body. `POST /api/assets` binds
 * `[FromBody] CreateAssetCommand command`, and that command wraps the
 * payload in a single `Dto` property — so the wire body is
 * `{ "dto": { ... } }`, not a flat object. `ApiService.createAsset()`
 * performs that wrapping; callers pass this type directly.
 */
export interface CreateAssetDto {
  readonly tag: string;
  readonly name: string;
  readonly categoryId: string;
  readonly vendorId: string | null;
  readonly serialNumber?: string | null;
  readonly model?: string | null;
  readonly description?: string | null;
  readonly purchaseDate?: string | null;      // ISO-8601 DateTimeOffset
  readonly purchaseCost?: number | null;
  readonly warrantyExpiry?: string | null;    // 'YYYY-MM-DD' (DateOnly)
  readonly notes?: string | null;
}

/** POST /api/assets — the actual wire body (nested under `dto`). */
export interface CreateAssetRequest {
  readonly dto: CreateAssetDto;
}

/**
 * PUT /api/assets/{id} body. Unlike create, this one IS flat — the
 * backend binds `[FromBody] UpdateAssetCommand command` directly.
 * `assetId` must equal the route id or the API returns 400.
 */
export interface UpdateAssetRequest {
  readonly assetId: string;
  readonly name: string;
  readonly categoryId: string;
  readonly vendorId: string | null;
  readonly serialNumber?: string | null;
  readonly model?: string | null;
  readonly description?: string | null;
  readonly purchaseDate?: string | null;
  readonly purchaseCost?: number | null;
  readonly warrantyExpiry?: string | null;
  readonly notes?: string | null;
}

/** POST /api/assets/{id}/assign body */
export interface AssignAssetRequest {
  readonly employeeId: string;
  readonly notes?: string | null;
}

/** POST /api/assets/{id}/assign response */
export interface AssignAssetResponse {
  readonly assignmentId: string;
}

/** POST /api/assets/{id}/return response */
export interface ReturnAssetResponse {
  readonly assignmentId: string;
}

// ---------- Assignment DTOs ----------

/** GET /api/assignments/* response item */
export interface AssetAssignmentDto {
  readonly id: string;
  readonly assetId: string;
  readonly employeeId: string;
  readonly assignedByUserId: string;
  readonly assignedAt: string;
  readonly returnedAt: string | null;
  readonly returnedByUserId: string | null;
  readonly notes: string | null;
  readonly isActive: boolean;
}

// ---------- Issue DTOs ----------

/** GET /api/issues response item */
export interface AssetIssueDto {
  readonly id: string;
  readonly assetId: string;
  readonly reportedByEmployeeId: string;
  readonly title: string;
  readonly description: string;
  readonly priority: IssuePriority;
  /** Serialised as the enum's `ToString()` name (JsonStringEnumConverter). */
  readonly status: AssetIssueStatus;
  readonly resolvedByUserId: string | null;
  readonly reportedAt: string;                // ISO-8601 DateTimeOffset
  readonly resolvedAt: string | null;
  readonly closedAt: string | null;
  readonly resolutionNotes: string | null;
}

/**
 * POST /api/issues body.
 *
 * The reporter is derived server-side from the authenticated user's
 * linked Employee row — the client never supplies it. (The backend
 * previously took `reportedByEmployeeId` in the body, which let any
 * authenticated user file an issue impersonating another employee.)
 */
export interface CreateAssetIssueRequest {
  readonly assetId: string;
  readonly title: string;
  readonly description: string;
  readonly priority: IssuePriority;
}

/** POST /api/issues/{id}/status body */
export interface UpdateIssueStatusRequest {
  readonly issueId: string;
  readonly newStatus: AssetIssueStatus;
  readonly resolutionNotes?: string | null;
}

// ---------- Maintenance DTOs ----------

/** A maintenance record as returned by the API. */
export interface MaintenanceRecordDto {
  readonly id: string;
  readonly assetId: string;
  readonly title: string;
  readonly description: string;
  readonly type: MaintenanceType;
  readonly loggedByUserId: string;
  readonly vendorId: string | null;
  readonly cost: number | null;
  readonly scheduledDate: string;            // 'YYYY-MM-DD' (DateOnly)
  readonly completedDate: string | null;      // 'YYYY-MM-DD' (DateOnly)
  /** Serialised as a plain string, not the enum. */
  readonly status: MaintenanceStatus;
  readonly notes: string | null;
  readonly resolutionNotes: string | null;
  readonly cancellationReason: string | null;
}

/** POST /api/maintenance body */
export interface CreateMaintenanceRecordRequest {
  readonly assetId: string;
  readonly title: string;
  readonly description: string;
  readonly type: MaintenanceType;
  readonly scheduledDate: string;            // 'YYYY-MM-DD' (DateOnly)
  readonly cost?: number | null;
  readonly vendorId?: string | null;
  readonly notes?: string | null;
}

/** PUT /api/maintenance/{id} body */
export interface UpdateMaintenanceRecordRequest {
  readonly maintenanceRecordId: string;
  readonly title: string;
  readonly description: string;
  readonly type: MaintenanceType;
  readonly scheduledDate: string;
  readonly cost?: number | null;
  readonly vendorId?: string | null;
  readonly notes?: string | null;
}

/** POST /api/maintenance/{id}/complete body */
export interface CompleteMaintenanceRequest {
  readonly maintenanceRecordId: string;
  readonly resolutionNotes: string;
  readonly completedDate?: string | null;
  readonly cost?: number | null;
}

// ---------- Employee DTOs ----------

/** POST /api/employees body */
export interface CreateEmployeeRequest {
  readonly employeeNumber: string;           // 'EMP-NNNNN'
  readonly firstName: string;
  readonly lastName: string;
  readonly email: string;
  readonly departmentId?: string | null;
  readonly managerId?: string | null;
}

// ---------- Dashboard + Reports ----------

/** GET /api/dashboard/summary response */
export interface DashboardSummary {
  readonly totalAssets: number;
  readonly availableAssets: number;
  readonly assignedAssets: number;
  readonly underMaintenanceAssets: number;
  readonly activeIssues: number;
  readonly activeAssignments: number;
  /** 'all' | 'team' | 'self' | 'unknown' */
  readonly scope: 'all' | 'team' | 'self' | 'unknown';
}

/** GET /api/reports/assets-by-status response */
export interface AssetsByStatusReport {
  readonly rows: readonly { readonly status: string; readonly count: number }[];
}

/** GET /api/reports/warranty-expiring response */
export interface WarrantyExpiringReport {
  readonly withinDays: number;
  readonly rows: readonly {
    readonly assetId: string;
    readonly assetTag: string;
    readonly assetName: string;
    /** 'YYYY-MM-DD' */
    readonly warrantyExpiry: string;
    readonly daysUntilExpiry: number;
  }[];
}

/** GET /api/reports/assignments-by-department response */
export interface AssignmentsByDepartmentReport {
  readonly rows: readonly {
    readonly departmentId: string;
    readonly departmentName: string;
    readonly activeAssignments: number;
    readonly headcount: number;
  }[];
}

// ---------- Generic envelopes ----------

/** Standard paged-list envelope (every list endpoint returns this). */
export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly totalCount: number;
  readonly pageNumber: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly hasNext: boolean;
  readonly hasPrevious: boolean;
}

/** RFC 7807 ProblemDetails — every non-2xx response carries this shape. */
export interface ProblemDetails {
  readonly type?: string;
  readonly title: string;
  readonly status: number;
  readonly detail?: string;
  readonly instance?: string;
  /** Present on 400 from FluentValidation. */
  readonly errors?: Record<string, readonly string[]>;
}

/** Normalised error the UI surfaces via the snackbar / form fields. */
export interface ApiError {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly fieldErrors?: Readonly<Record<string, readonly string[]>>;
}

// ---------- Query-string types ----------

/** GET /api/assets query params (every field is optional). */
export interface AssetListQuery {
  readonly pageNumber?: number;
  readonly pageSize?: number;
  readonly status?: AssetStatus;
  readonly categoryId?: string;
}

/** GET /api/issues query params (every field is optional). */
export interface IssueListQuery {
  readonly pageNumber?: number;
  readonly pageSize?: number;
  readonly status?: AssetIssueStatus;
  readonly assetId?: string;
}
