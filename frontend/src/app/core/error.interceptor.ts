import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

/**
 * Sends the user to the common error page when the API fails with a server error.
 * 4xx responses (validation, not found) are left to the calling component.
 * Requests sent with the `X-Skip-Error-Page` header are never redirected.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const skip = req.headers.has('X-Skip-Error-Page');
  const request = skip ? req.clone({ headers: req.headers.delete('X-Skip-Error-Page') }) : req;

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      if (!skip && (error.status === 0 || error.status >= 500)) {
        const message =
          error.error?.detail ?? 'We could not reach the server. Please try again in a moment.';
        router.navigate(['/error'], { state: { message } });
      }
      return throwError(() => error);
    }),
  );
};
