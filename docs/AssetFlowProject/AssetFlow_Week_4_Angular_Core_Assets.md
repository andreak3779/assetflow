# AssetFlow — Week 4
## Angular Frontend — Core, Auth, Dashboard & Assets (Spec-First)
**Phases covered:** Phase 5 (first half)
**Estimated days:** 5

---

## Goal This Week

Build the Angular core and primary features spec-first. Every component has a `.spec.ts` file created before the component template is written. NgRx stores are tested for their reducers and selectors before effects are wired.

## What You Will Have Built by Friday

- Jest configured as the Angular test runner (faster TDD loop than Karma)
- Core module (auth service, interceptors, guards) with specs
- Auth and asset NgRx stores tested
- App shell with role-aware navigation
- Login component with spec
- Dashboard with spec
- Asset list, detail, and form with specs
- Assign and return dialogs with specs
- `ng test` green throughout

---

## Suggested Daily Rhythm

| Day | Focus |
|---|---|
| Monday | Jest setup + core module specs → implementations |
| Tuesday | NgRx store tests (auth + assets) → implementations |
| Wednesday | App shell + login spec → login component |
| Thursday | Dashboard spec → dashboard; asset list spec → asset list |
| Friday | Asset detail spec → detail; asset form + dialogs specs → implementations |

---

## Angular TDD Cycle

```
1. Create Component:      ng generate component features/assets/asset-list --skip-tests=false
2. Open .spec.ts:         the generated spec is your starting point
3. Write failing test:    describe what the component should DO, not how
4. Run:                   npx jest --watch
5. Implement:             write template + class to make the spec pass
6. Refactor, repeat
```

---

## ✅ Phase 5 (First Half) — Core, Auth, Dashboard, Assets

### Jest Setup (Replaces Karma)

Jest gives a faster, watch-mode friendly TDD loop — no browser required.

```bash
npm uninstall karma karma-chrome-launcher karma-coverage karma-jasmine karma-jasmine-html-reporter @types/jasmine jasmine-core

npm install --save-dev jest @types/jest jest-preset-angular ts-jest @testing-library/angular @testing-library/jest-dom ng-mocks
```

Create `setup-jest.ts`:
```typescript
import 'jest-preset-angular/setup-jest';
import '@testing-library/jest-dom';
```

Create `jest.config.js`:
```javascript
module.exports = {
  preset: 'jest-preset-angular',
  setupFilesAfterFramework: ['<rootDir>/setup-jest.ts'],
  testPathPattern: '.*\\.spec\\.ts$',
  transform: { '^.+\\.(ts|mjs|js|html)$': 'jest-preset-angular' },
  moduleNameMapper: { '@app/(.*)': '<rootDir>/src/app/$1' },
  collectCoverageFrom: [
    'src/app/**/*.ts',
    '!src/app/**/*.module.ts',
    '!src/app/**/*.routes.ts'
  ],
  coverageThreshold: {
    global: { lines: 70 }
  }
};
```

Update `package.json` scripts:
```json
{
  "scripts": {
    "test": "jest",
    "test:watch": "jest --watch",
    "test:coverage": "jest --coverage"
  }
}
```

- [ ] `npm test` runs with 0 tests, 0 failures — baseline confirmed

---

### Core Module — Spec-First

#### AuthService

```typescript
// src/app/core/auth.service.spec.ts
describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [AuthService]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    sessionStorage.clear();
  });

  afterEach(() => httpMock.verify());

  it('should store token on successful login', () => {
    service.login('admin@test.com', 'password').subscribe();

    const req = httpMock.expectOne('/api/auth/login');
    req.flush({ accessToken: 'fake.jwt.token', refreshToken: 'refresh', role: 'Admin' });

    expect(sessionStorage.getItem('af_access_token')).toBe('fake.jwt.token');
  });

  it('should return null role when not logged in', () => {
    expect(service.getRole()).toBeNull();
  });

  it('should clear tokens on logout', () => {
    sessionStorage.setItem('af_access_token', 'some-token');
    service.logout();
    expect(sessionStorage.getItem('af_access_token')).toBeNull();
  });

  it('should return false for isLoggedIn when token is expired', () => {
    // Create a JWT with exp in the past
    const expiredPayload = btoa(JSON.stringify({ exp: Math.floor(Date.now() / 1000) - 3600 }));
    sessionStorage.setItem('af_access_token', `header.${expiredPayload}.signature`);
    expect(service.isLoggedIn()).toBe(false);
  });
});
```

Run `npx jest --watch` → **RED**. Implement `auth.service.ts` → **GREEN**.

#### JWT Interceptor

```typescript
// src/app/core/jwt.interceptor.spec.ts
describe('jwtInterceptor', () => {
  it('should attach Authorization header when token exists', () => {
    // Arrange: mock AuthService to return a token
    // Act: make an HTTP request through the interceptor
    // Assert: request has Authorization: Bearer <token>
  });

  it('should not attach Authorization header when no token', () => {
    // Assert: request has no Authorization header
  });
});
```

#### Auth Guard

```typescript
// src/app/core/auth.guard.spec.ts
describe('authGuard', () => {
  it('should allow navigation when user is logged in', () => {
    // Mock AuthService.isLoggedIn() = true
    // Assert: guard returns true
  });

  it('should redirect to /login when not logged in', () => {
    // Mock AuthService.isLoggedIn() = false
    // Assert: guard returns UrlTree to /login
  });
});
```

- [ ] `auth.service.ts` spec written + passing
- [ ] `jwt.interceptor.ts` spec written + passing
- [ ] `auth.guard.ts` spec written + passing
- [ ] `role.guard.ts` spec written + passing
- [ ] `error.interceptor.ts` spec written + passing

---

### NgRx Auth Store — Tests First

```typescript
// src/app/store/auth/auth.reducer.spec.ts
describe('authReducer', () => {
  it('should set loading true on login action', () => {
    const state = authReducer(initialAuthState, AuthActions.login({
      email: 'a@b.com', password: 'pass'
    }));
    expect(state.loading).toBe(true);
    expect(state.error).toBeNull();
  });

  it('should set user and clear loading on loginSuccess', () => {
    const user: AuthUser = { id: '1', email: 'a@b.com', role: 'Admin' };
    const state = authReducer(
      { ...initialAuthState, loading: true },
      AuthActions.loginSuccess({ user })
    );
    expect(state.user).toEqual(user);
    expect(state.loading).toBe(false);
  });

  it('should set error on loginFailure', () => {
    const state = authReducer(
      { ...initialAuthState, loading: true },
      AuthActions.loginFailure({ error: 'Invalid credentials.' })
    );
    expect(state.error).toBe('Invalid credentials.');
    expect(state.loading).toBe(false);
    expect(state.user).toBeNull();
  });

  it('should clear user on logout', () => {
    const state = authReducer(
      { ...initialAuthState, user: { id: '1', email: 'a@b.com', role: 'Admin' } },
      AuthActions.logout()
    );
    expect(state.user).toBeNull();
  });
});
```

```typescript
// src/app/store/auth/auth.selectors.spec.ts
describe('authSelectors', () => {
  const state: AuthState = {
    user: { id: '1', email: 'a@b.com', role: 'Admin' },
    loading: false, error: null
  };

  it('selectIsAdmin should return true for Admin role', () => {
    expect(selectIsAdmin.projector(state.user)).toBe(true);
  });

  it('selectIsAdmin should return false for Employee role', () => {
    const employee = { ...state.user!, role: 'Employee' as const };
    expect(selectIsAdmin.projector(employee)).toBe(false);
  });
});
```

- [ ] `auth.reducer.spec.ts` → `auth.reducer.ts` → GREEN
- [ ] `auth.selectors.spec.ts` → `auth.selectors.ts` → GREEN
- [ ] `auth.effects.spec.ts` → `auth.effects.ts` → GREEN

---

### NgRx Asset Store — Tests First

```typescript
// src/app/store/assets/asset.reducer.spec.ts
describe('assetReducer', () => {
  it('should set loading true on LoadAssets', () => {
    const state = assetReducer(initialAssetState, AssetActions.loadAssets({
      status: null, categoryId: null, page: 1, pageSize: 10
    }));
    expect(state.loading).toBe(true);
  });

  it('should populate entities on LoadAssetsSuccess', () => {
    const assets: Asset[] = [
      { id: '1', assetTag: 'AST-00001', name: 'Laptop', status: 'Available', categoryName: 'HW', vendorName: null, assigneeName: null }
    ];
    const state = assetReducer(
      { ...initialAssetState, loading: true },
      AssetActions.loadAssetsSuccess({ assets, totalCount: 1 })
    );
    expect(selectAll(state)).toHaveLength(1);
    expect(state.loading).toBe(false);
  });
});
```

```typescript
// src/app/store/assets/asset.effects.spec.ts
describe('AssetEffects', () => {
  it('loadAssets$ should dispatch loadAssetsSuccess on API success', () => {
    // Use provideMockActions and mock ApiService
    // Assert: effect dispatches loadAssetsSuccess with returned data
  });

  it('loadAssets$ should dispatch loadAssetsFailure on API error', () => {
    // Mock ApiService to throw
    // Assert: effect dispatches loadAssetsFailure
  });
});
```

- [ ] `asset.reducer.spec.ts` → reducer → GREEN
- [ ] `asset.selectors.spec.ts` → selectors → GREEN
- [ ] `asset.effects.spec.ts` → effects → GREEN

---

### Feature: Login Component (Spec-First)

```typescript
// src/app/features/auth/login.component.spec.ts
describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let store: MockStore;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginComponent, ReactiveFormsModule],
      providers: [provideMockStore({ initialState: { auth: initialAuthState } })]
    }).compileComponents();

    fixture = TestBed.createComponent(LoginComponent);
    store = TestBed.inject<MockStore>(Store);
    fixture.detectChanges();
  });

  it('should disable submit button when form is invalid', () => {
    const button = fixture.nativeElement.querySelector('button[type=submit]');
    expect(button.disabled).toBe(true);
  });

  it('should dispatch login action with form values on submit', () => {
    const dispatchSpy = jest.spyOn(store, 'dispatch');

    fixture.componentInstance.form.setValue({
      email: 'admin@test.com',
      password: 'password'
    });
    fixture.detectChanges();

    fixture.nativeElement.querySelector('button[type=submit]').click();

    expect(dispatchSpy).toHaveBeenCalledWith(
      AuthActions.login({ email: 'admin@test.com', password: 'password' })
    );
  });

  it('should display error message when auth error exists in store', () => {
    store.setState({ auth: { ...initialAuthState, error: 'Invalid credentials.' } });
    fixture.detectChanges();

    const errorEl = fixture.nativeElement.querySelector('[data-testid="auth-error"]');
    expect(errorEl.textContent).toContain('Invalid credentials.');
  });
});
```

- [ ] Spec written (RED) → `login.component.ts` + template implemented (GREEN)

---

### Feature: Dashboard (Spec-First)

```typescript
// src/app/features/dashboard/dashboard.component.spec.ts
describe('DashboardComponent', () => {
  it('should dispatch LoadDashboardSummary on init', () => {
    // Assert: store.dispatch called with LoadDashboardSummary
  });

  it('should display total asset count from store', () => {
    // Set store state with summary.totalAssets = 42
    // Assert: element with data-testid="total-assets" shows "42"
  });

  it('should show loading skeleton while summary is null', () => {
    // Set store state loading = true
    // Assert: loading skeleton visible, cards hidden
  });
});
```

- [ ] Spec written → dashboard component implemented → GREEN
- [ ] Summary cards (4 total) bound to store selectors
- [ ] Charts rendered (Chart.js doughnut + bar)
- [ ] Warranty expiring table

### Feature: Asset List (Spec-First)

```typescript
// src/app/features/assets/asset-list.component.spec.ts
describe('AssetListComponent', () => {
  it('should dispatch LoadAssets on init', () => { /* ... */ });

  it('should render one row per asset in the store', () => {
    // Set store with 3 assets
    // Assert: mat-table has 3 data rows
  });

  it('should show New Asset button only for Admin role', () => {
    // Set admin store state
    // Assert: button visible

    // Set employee store state
    // Assert: button not in DOM
  });

  it('should dispatch LoadAssets with status filter when chip selected', () => {
    // Click "Assigned" filter chip
    // Assert: dispatch called with { status: 'Assigned', page: 1 }
  });
});
```

- [ ] Spec written → `asset-list.component.ts` + template → GREEN

### Feature: Asset Detail (Spec-First)

```typescript
// src/app/features/assets/asset-detail.component.spec.ts
describe('AssetDetailComponent', () => {
  it('should dispatch LoadAssetById with route param on init', () => { /* ... */ });

  it('should show Assign button only when asset status is Available and role is Admin', () => { /* ... */ });

  it('should show Return button only when asset status is Assigned and role is Admin', () => { /* ... */ });

  it('should display assignment history table with correct row count', () => { /* ... */ });
});
```

### Feature: Assign Dialog (Spec-First)

```typescript
// src/app/features/assets/assign-dialog.component.spec.ts
describe('AssignDialogComponent', () => {
  it('should disable confirm button when no employee selected', () => { /* ... */ });

  it('should emit assignmentData with employeeId and notes on confirm', () => {
    // Select employee, enter notes
    // Click confirm
    // Assert: dialog closes with correct data
  });
});
```

- [ ] Spec written → `assign-dialog.component.ts` → GREEN
- [ ] Spec written → `return-dialog.component.ts` → GREEN
- [ ] Spec written → `asset-form.component.ts` → GREEN

---

### `data-testid` Convention

Always use `data-testid` attributes in templates for test selectors — never use CSS classes (they change for styling) or element types (they change for semantics):

```html
<!-- Good -->
<span data-testid="asset-status-chip">{{ asset.status }}</span>
<button data-testid="assign-button" (click)="openAssignDialog()">Assign</button>

<!-- Avoid in tests -->
<span class="status-chip primary">{{ asset.status }}</span>
```

In specs: `fixture.nativeElement.querySelector('[data-testid="assign-button"]')`

---

### Week 4 Wrap-Up Checklist

- [ ] `npm test` green — 40+ Angular specs passing
- [ ] Every component has a `.spec.ts` file
- [ ] No component was written before its spec
- [ ] NgRx reducers tested independently of effects
- [ ] `data-testid` attributes used consistently in all templates
- [ ] Login flow works end-to-end in the browser
- [ ] Asset assign → return cycle works with real API
- [ ] Feature branch merged to `develop` via PR

---

## Common TDD Gotchas This Week

**Test the store contract, not the API.** Component tests should mock the store and assert that the right actions are dispatched. They should never make real HTTP calls — that's what the backend integration tests handle.

**`MockStore.setState` replaces the entire state.** When calling `store.setState(...)`, provide the full state shape — not just the slice you're interested in. Use spread to preserve other slices: `{ ...appState, auth: { ...initialAuthState, user } }`.

**`mat-table` rows in tests.** Angular Material's `mat-table` renders rows asynchronously. After setting store state, call `fixture.detectChanges()` and then check for `.mat-row` elements. If rows don't appear, wrap the assertion in `waitForAsync`.

**Jest and Angular Material.** Some Material components use animations that need to be disabled in tests. Add `NoopAnimationsModule` to every `TestBed` that imports Material components.
