import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ProblemDetails } from './models';

const withToken = (req: HttpRequest<unknown>, token: string | null) =>
  token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

/**
 * Adds the JWT to every API call. If the API answers 401 (token expired), it tries
 * the refresh token once and replays the original request; if that fails, logs out.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  if (req.url.includes('/api/auth/')) return next(req);

  return next(withToken(req, auth.accessToken)).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status !== 401 || !auth.isLoggedIn()) return throwError(() => err);
      return auth.refresh().pipe(
        switchMap(() => next(withToken(req, auth.accessToken))),
        catchError(refreshErr => {
          auth.logout();
          return throwError(() => refreshErr);
        })
      );
    })
  );
};

/**
 * Global error UI: shows one snackbar with the API's ProblemDetails message.
 * 400 validation errors are left to the form so they can be shown next to each field.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snackBar = inject(MatSnackBar);
  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      const problem = err.error as ProblemDetails | null;
      let message: string | null = null;
      if (err.status === 0) message = 'Cannot reach the server. The demo API may be waking up, please retry in a few seconds.';
      else if (err.status === 403) message = 'You do not have permission to do that.';
      else if (err.status === 429) message = 'Too many attempts. Please wait a minute.';
      else if (err.status !== 400 && err.status !== 401) message = problem?.detail ?? problem?.title ?? 'Something went wrong.';
      if (message) snackBar.open(message, 'Close', { duration: 5000 });
      return throwError(() => err);
    })
  );
};
