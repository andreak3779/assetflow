import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { errorInterceptor } from './error.interceptor';
import { ErrorService } from './error.service';

/**
 * errorInterceptor contract:
 *   - 2xx: pass through.
 *   - 400: snackbar "Please check the highlighted fields." + rethrow.
 *   - 401: pass through (jwtInterceptor handles logout).
 *   - 403: snackbar "You don't have access to this resource." + rethrow.
 *   - 404: snackbar "Not found." + rethrow.
 *   - 409: snackbar with the ProblemDetails.detail verbatim (domain meaning).
 *   - 5xx: snackbar "Something went wrong. Please try again." + rethrow.
 *   - Other: snackbar with status code + rethrow.
 */

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let errorService: ErrorService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        {
          provide: ErrorService,
          useValue: {
            showSnackbar: jest.fn(),
          },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    errorService = TestBed.inject(ErrorService);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('passes through 200', (done) => {
    http.get('/api/dashboard/summary').subscribe(() => done());
    httpTesting.expectOne('/api/dashboard/summary').flush({});
  });

  it('does NOT snackbar 401 (jwtInterceptor owns it)', (done) => {
    http.get('/api/dashboard/summary').subscribe({
      error: () => {
        // The error path is synchronous — `flush` below triggers it before
        // the assertions run, so the callback itself is a no-op and the
        // trailing `done()` stays the single completion signal.
      },
    });
    httpTesting.expectOne('/api/dashboard/summary').flush(
      { title: 'Unauthorized', status: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    expect(errorService.showSnackbar).not.toHaveBeenCalled();
    done();
  });

  it('snackbars a generic message on 400', (done) => {
    http.get('/api/assets').subscribe({
      error: () => {
        // Synchronous error path — see the 401 test above.
      },
    });
    httpTesting.expectOne('/api/assets').flush(
      { title: 'Validation failed', status: 400 },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(errorService.showSnackbar).toHaveBeenCalledWith(
      expect.stringContaining('highlighted fields'),
    );
    done();
  });

  it('snackbars the ProblemDetails.detail verbatim on 409', (done) => {
    http.post('/api/assets', {}).subscribe({
      error: () => {
        // Synchronous error path — see the 401 test above.
      },
    });
    httpTesting.expectOne('/api/assets').flush(
      { title: 'Conflict', status: 409, detail: 'Asset tag AST-00001 already exists.' },
      { status: 409, statusText: 'Conflict' },
    );
    expect(errorService.showSnackbar).toHaveBeenCalledWith(
      'Asset tag AST-00001 already exists.',
    );
    done();
  });

  it('snackbars "not found" on 404', (done) => {
    http.get('/api/assets/00000000-0000-0000-0000-000000000000').subscribe({
      error: () => {
        // Synchronous error path — see the 401 test above.
      },
    });
    httpTesting.expectOne('/api/assets/00000000-0000-0000-0000-000000000000').flush(
      { title: 'Not found', status: 404 },
      { status: 404, statusText: 'Not Found' },
    );
    expect(errorService.showSnackbar).toHaveBeenCalledWith('Not found.');
    done();
  });

  it('snackbars the access-denied message on 403', (done) => {
    http.get('/api/reports/assets-by-status').subscribe({
      error: () => {
        // Synchronous error path — see the 401 test above.
      },
    });
    httpTesting.expectOne('/api/reports/assets-by-status').flush(
      { title: 'Forbidden', status: 403 },
      { status: 403, statusText: 'Forbidden' },
    );
    expect(errorService.showSnackbar).toHaveBeenCalledWith(
      expect.stringContaining("don't have access"),
    );
    done();
  });

  it('snackbars a fallback on 5xx', (done) => {
    http.get('/api/dashboard/summary').subscribe({
      error: () => {
        // Synchronous error path — see the 401 test above.
      },
    });
    httpTesting.expectOne('/api/dashboard/summary').flush(
      { title: 'Internal Server Error', status: 500 },
      { status: 500, statusText: 'Internal Server Error' },
    );
    expect(errorService.showSnackbar).toHaveBeenCalledWith(
      expect.stringContaining('went wrong'),
    );
    done();
  });
});
