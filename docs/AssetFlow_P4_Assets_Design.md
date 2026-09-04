# AssetFlow P4 — Assets Feature Design

Companion to `AssetFlow_P4_Angular_Plan.md` (D5).

## Routes

```
/assets                              → AssetListComponent (paged, filtered)
/assets/:id                          → AssetDetailComponent (one asset)
```

`AssetFormDialogComponent` is opened from both via `MatDialog`
(create from list, edit from detail). It's not a routed component.

## List view

```
+--------------------------------------------------------+
| <mat-toolbar>                                          |
|   Assets                              [Create asset]   |
|   <filters>                                            |
|     [Status ▾] [Category ▾]  [Search]                   |
|   </filters>                                           |
+--------------------------------------------------------+
| <mat-table data-testid="asset-list-table">             |
|   Tag        Name              Status    Actions        |
|   AST-00001  Dell Latitude     Available [View]         |
|   AST-00002  HP ProBook        Assigned  [View]         |
|   ...                                                  |
| </mat-table>                                           |
| <mat-paginator [pageSizeOptions]="[10,25,50,100]">      |
+--------------------------------------------------------+
```

### Columns

| Column | Source | Notes |
|---|---|---|
| Tag | `AssetDto.tag` | Monospace, fixed width |
| Name | `AssetDto.name` | Truncates at 40 chars with tooltip |
| Status | `AssetDto.status` | `<app-status-chip>` |
| Category | Lookup name (joined client-side) | "—" if unknown |
| Actions | `<button>View</button>` | Navigates to `/assets/:id` |

### Filters

- Status (mat-select, all values + "All")
- Category (mat-select, populated from `GET /api/categories`)
- Search (mat-input, client-side filter on tag + name for now —
  backend filtering by name not implemented yet)

### Paging

Server-driven via `pageNumber` + `pageSize` query params. Sort is
implicit (most recent first — backend default).

## Detail view

```
+--------------------------------------------------------+
| <mat-toolbar>                                          |
|   < Back    AST-00001  Dell Latitude 5540   [Edit]    |
| </mat-toolbar>                                         |
+--------------------------------------------------------+
| <mat-tab-group>                                        |
|   <mat-tab label="Details">                            |
|     <dl>                                               |
|       <dt>Tag</dt>          <dd>AST-00001</dd>         |
|       <dt>Name</dt>         <dd>Dell Latitude 5540</dd>|
|       <dt>Status</dt>       <dd>Available</dd>         |
|       <dt>Category</dt>     <dd>Laptops</dd>           |
|       <dt>Vendor</dt>       <dd>Dell Inc.</dd>        |
|       <dt>Serial</dt>       <dd>SN-12345</dd>         |
|       <dt>Model</dt>        <dd>Latitude 5540</dd>     |
|       <dt>Purchase date</dt> <dd>2025-01-15</dd>      |
|       <dt>Purchase cost</dt> <dd>$1,450.00</dd>       |
|       <dt>Warranty until</dt><dd>2028-01-15</dd>      |
|       <dt>Notes</dt>        <dd>Standard issue</dd>   |
|     </dl>                                              |
|   </mat-tab>                                           |
|   <mat-tab label="Assignment">                         |
|     [current employee + history]                       |
|     [Assign] / [Return] buttons (role-gated)           |
|   </mat-tab>                                           |
| </mat-tab-group>                                       |
+--------------------------------------------------------+
```

### Assign button

- Opens `AssignDialogComponent` with a mat-select of active employees
  (from `GET /api/employees`).
- On submit: dispatches `assets.assign({ assetId, employeeId })`.
- Refresh the detail on success.

### Return button

- Visible only when the asset is `Assigned`.
- Confirm dialog ("Return this asset from <employee name>?")
- On confirm: dispatches `assets.return({ assetId })`.

### Role-gating

The Assign/Return buttons are visible to Admin and Manager only.
For now, hide via `*ngIf="auth.isManager() || auth.isAdmin()"`. The
backend enforces the actual `ManagerOrAbove` policy.

## Form dialog

Reactive form (`FormGroup`) with these controls:

| Field | Validators |
|---|---|
| `tag` | required, `Validators.pattern(/^AST-\d{5}$/)` |
| `name` | required, maxLength 200 |
| `categoryId` | required (mat-select, populated from lookup) |
| `vendorId` | optional (mat-select, "None" choice) |
| `serialNumber` | optional, maxLength 100 |
| `model` | optional, maxLength 100 |
| `description` | optional, maxLength 2000 |
| `purchaseDate` | optional (matDatepicker) |
| `purchaseCost` | optional, min 0 |
| `warrantyExpiry` | optional (matDatepicker, must be after purchaseDate if both set) |
| `notes` | optional, maxLength 2000 |

### Error display

For 400 responses with `errors` (FluentValidation's field map), display
inline below the field. The `ErrorInterceptor` doesn't intercept 400
snackbar — the form does it locally.

## NgRx state

```typescript
interface AssetsState {
  list: {
    items: AssetDto[];
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    filters: AssetListQuery;
    isLoading: boolean;
    error: string | null;
  };
  current: {
    asset: AssetDetailDto | null;
    isLoading: boolean;
    error: string | null;
  };
  lookups: {
    categories: CategoryDto[];
    employees: EmployeeDto[];
    isLoading: boolean;
  };
}
```

## Actions

```
LoadList           ({ query })
LoadListSuccess    ({ items, totalCount, pageNumber, pageSize })
LoadListFailure    ({ error })

LoadCurrent        ({ id })
LoadCurrentSuccess ({ asset })
LoadCurrentFailure ({ error })

Create             ({ request })
CreateSuccess      ({ asset })
CreateFailure      ({ error })

Update             ({ id, request })
UpdateSuccess      ({ asset })
UpdateFailure      ({ error })

Assign             ({ assetId, employeeId })
AssignSuccess      ({ assignmentId })
AssignFailure      ({ error })

Return             ({ assetId })
ReturnSuccess      ()
ReturnFailure      ({ error })

LoadLookups        ()
LoadLookupsSuccess ({ categories, employees })
LoadLookupsFailure ({ error })
```

## Effects

- `loadList$` → `api.getAssets(query)` → success/failure
- `loadCurrent$` → `api.getAsset(id)` → success/failure
- `create$` → `api.createAsset(req)` → success/failure + show snackbar
- `update$` → `api.updateAsset(id, req)` → success/failure + show snackbar
- `assign$` → `api.assign(assetId, req)` → success/failure + reload current
- `return$` → `api.return(assetId)` → success/failure + reload current
- `loadLookups$` → `api.getCategories()` + `api.getEmployees()` in parallel

## data-testid contract

```
List:
  [data-testid="asset-list-filter-status"]
  [data-testid="asset-list-filter-category"]
  [data-testid="asset-list-search-input"]
  [data-testid="asset-list-create-button"]
  [data-testid="asset-list-row"]             per row
  [data-testid="asset-list-view-button"]     per row

Detail:
  [data-testid="asset-detail-tag"]
  [data-testid="asset-detail-name"]
  [data-testid="asset-detail-status-chip"]
  [data-testid="asset-detail-edit-button"]
  [data-testid="asset-detail-assign-button"]
  [data-testid="asset-detail-return-button"]
  [data-testid="asset-detail-back-button"]

Form dialog:
  [data-testid="asset-form-tag-input"]
  [data-testid="asset-form-name-input"]
  [data-testid="asset-form-category-select"]
  [data-testid="asset-form-vendor-select"]
  [data-testid="asset-form-serial-input"]
  [data-testid="asset-form-model-input"]
  [data-testid="asset-form-description-input"]
  [data-testid="asset-form-purchase-date-input"]
  [data-testid="asset-form-purchase-cost-input"]
  [data-testid="asset-form-warranty-expiry-input"]
  [data-testid="asset-form-notes-input"]
  [data-testid="asset-form-submit-button"]
  [data-testid="asset-form-cancel-button"]

Assign dialog:
  [data-testid="asset-assign-employee-select"]
  [data-testid="asset-assign-submit-button"]
```

## Files

```
features/assets/
├── asset-list.component.ts
├── asset-list.component.spec.ts          (optional — list is mostly declarative)
├── asset-detail.component.ts
├── asset-detail.component.spec.ts        (optional)
├── asset-form-dialog.component.ts
└── asset-form-dialog.component.spec.ts   (optional)

store/assets/
├── assets.actions.ts
├── assets.reducer.ts
├── assets.selectors.ts
└── assets.effects.ts
```
