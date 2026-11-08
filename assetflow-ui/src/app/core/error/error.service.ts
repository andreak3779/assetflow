import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

/**
 * Surfaces short, user-facing failure messages through Material's
 * snackbar.
 */
@Injectable({ providedIn: 'root' })
export class ErrorService {
  private readonly snackBar = inject(MatSnackBar);

  /** Shows a dismissible snackbar for five seconds. */
  showSnackbar(message: string): void {
    this.snackBar.open(message, 'Dismiss', { duration: 5000 });
  }
}