import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';

/**
 * Login page.
 *
 * A reactive form with client-side validation (email format, minimum
 * password length) that posts to `POST /api/auth/login` via
 * `AuthService`. On success the user lands on the dashboard.
 *
 * The API's own error body (RFC 7807 `detail`) is surfaced inline
 * rather than as a snackbar, because a failed login is a form-level
 * outcome — `ErrorInterceptor` deliberately skips the 401.
 */
@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <main class="login" id="main-content">
      <section class="login__card">
        <h1 class="login__title">AssetFlow</h1>
        <p class="login__subtitle">Sign in to manage your assets.</p>

        <form class="login__form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <label class="login__field">
            <span class="login__label">Email</span>
            <input
              class="login__input"
              type="email"
              formControlName="email"
              autocomplete="username"
              data-testid="login-email"
              required
            />
          </label>
          @if (emailError()) {
            <p class="login__error" data-testid="login-email-error">{{ emailError() }}</p>
          }

          <label class="login__field">
            <span class="login__label">Password</span>
            <input
              class="login__input"
              type="password"
              formControlName="password"
              autocomplete="current-password"
              data-testid="login-password"
              required
            />
          </label>
          @if (passwordError()) {
            <p class="login__error" data-testid="login-password-error">{{ passwordError() }}</p>
          }

          @if (serverError()) {
            <p class="login__error" data-testid="login-server-error">{{ serverError() }}</p>
          }

          <button
            class="login__submit"
            type="submit"
            data-testid="login-submit"
            [disabled]="submitting()"
          >
            {{ submitting() ? 'Signing in…' : 'Sign in' }}
          </button>
        </form>
      </section>
    </main>
  `,
  styles: [
    `
      .login {
        display: flex;
        align-items: center;
        justify-content: center;
        min-height: 100vh;
        padding: 1.5rem;
      }
      .login__card {
        width: 100%;
        max-width: 22rem;
        padding: 2rem;
        border: 1px solid var(--mat-sys-outline-variant);
        border-radius: 0.75rem;
        background: var(--mat-sys-surface-container-low);
      }
      .login__title {
        margin: 0 0 0.25rem;
        font: var(--mat-sys-headline-medium);
      }
      .login__subtitle {
        margin: 0 0 1.5rem;
        color: var(--mat-sys-on-surface-variant);
      }
      .login__form {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
      }
      .login__field {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
        margin-bottom: 0.75rem;
      }
      .login__label {
        font: var(--mat-sys-label-large);
      }
      .login__input {
        padding: 0.5rem 0.75rem;
        border: 1px solid var(--mat-sys-outline);
        border-radius: 0.25rem;
        background: var(--mat-sys-surface);
        color: inherit;
        font: inherit;
      }
      .login__error {
        margin: 0 0 0.5rem;
        color: var(--mat-sys-error);
        font: var(--mat-sys-body-small);
      }
      .login__submit {
        margin-top: 0.5rem;
        padding: 0.625rem 1rem;
        border: none;
        border-radius: 0.25rem;
        background: var(--mat-sys-primary);
        color: var(--mat-sys-on-primary);
        font: inherit;
        font-weight: 500;
        cursor: pointer;
      }
      .login__submit:disabled {
        opacity: 0.6;
        cursor: progress;
      }
    `,
  ],
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** The login form. Email format + minimum password length. */
  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  /** True while the login request is in flight. */
  readonly submitting = signal(false);

  /** A server-side error message, if the API rejected the credentials. */
  readonly serverError = signal<string | null>(null);

  /** The validation message for the email field, if any. */
  emailError(): string | null {
    const control = this.form.controls.email;
    if (!control.touched) {
      return null;
    }
    if (control.hasError('required')) {
      return 'Email is required.';
    }
    if (control.hasError('email')) {
      return 'Enter a valid email address.';
    }
    return null;
  }

  /** The validation message for the password field, if any. */
  passwordError(): string | null {
    const control = this.form.controls.password;
    if (!control.touched) {
      return null;
    }
    if (control.hasError('required')) {
      return 'Password is required.';
    }
    if (control.hasError('minlength')) {
      return 'Password must be at least 8 characters.';
    }
    return null;
  }

  /** Validates and submits the form. */
  submit(): void {
    this.serverError.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    const { email, password } = this.form.getRawValue();

    this.auth.login(email, password).subscribe({
      next: () => {
        this.submitting.set(false);
        void this.router.navigate(['/dashboard']);
      },
      error: () => {
        this.submitting.set(false);
        this.serverError.set('Invalid email or password.');
      },
    });
  }
}
