import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../../auth/auth.service';

function isAuthLoginOrRegisterUrl(url: string): boolean {
  const u = url.toLowerCase();
  return u.includes('/api/auth/login') || u.includes('/api/auth/register');
}

function problemDetailMessage(err: HttpErrorResponse): string | null {
  const body = err.error;
  if (body && typeof body === 'object' && 'detail' in body) {
    const d = (body as { detail?: unknown }).detail;
    if (typeof d === 'string' && d.trim().length > 0) {
      return d;
    }
  }
  return null;
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const snackBar = inject(MatSnackBar);

  return next(req).pipe(
    catchError((err: unknown) => {
      if (!(err instanceof HttpErrorResponse)) {
        return throwError(() => err);
      }

      const status = err.status;

      if (status === 401) {
        if (isAuthLoginOrRegisterUrl(req.url)) {
          const msg = problemDetailMessage(err) ?? 'Invalid email or password.';
          snackBar.open(msg, 'Dismiss', { duration: 8000, panelClass: 'error-snackbar' });
          return throwError(() => err);
        }
        auth.clearSession();
        void router.navigate(['/login']);
        snackBar.open('Your session has expired. Please sign in again.', 'Dismiss', {
          duration: 8000,
          panelClass: 'error-snackbar',
        });
        return throwError(() => err);
      }

      if (status === 400 || status === 422 || status === 409) {
        const msg = problemDetailMessage(err) ?? err.message ?? 'Request could not be completed.';
        snackBar.open(msg, 'Dismiss', { duration: 8000, panelClass: 'error-snackbar' });
        return throwError(() => err);
      }

      return throwError(() => err);
    }),
  );
};
