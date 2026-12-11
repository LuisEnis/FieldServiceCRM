import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

// These calls happen before there is a token, or end the session, so they never get one.
const AUTH_PATHS = ['/auth/login', '/auth/refresh', '/auth/logout'];

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);

  // Only our own API gets the token, never other sites (fonts, third parties).
  const isApiRequest = request.url.startsWith(environment.apiUrl);
  const isAuthRequest = AUTH_PATHS.some(path => request.url.startsWith(environment.apiUrl + path));

  if (!isApiRequest || isAuthRequest) {
    return next(request);
  }

  const tokenUsed = auth.getAccessToken();

  return next(withToken(request, tokenUsed)).pipe(
    catchError((error: unknown) => {
      const accessTokenExpired =
        error instanceof HttpErrorResponse && error.status === 401 && auth.isLoggedIn();

      if (!accessTokenExpired) {
        return throwError(() => error);
      }

      // Another request may already have refreshed the token while this one was in flight.
      const latestToken = auth.getAccessToken();
      if (latestToken && latestToken !== tokenUsed) {
        return next(withToken(request, latestToken));
      }

      return auth.refresh().pipe(
        // Only the server rejecting the session (or having no session to refresh) ends it.
        // A network problem or a busy server keeps the user signed in, so they can simply try again.
        catchError(refreshError => {
          const rejected =
            !(refreshError instanceof HttpErrorResponse) ||
            refreshError.status === 400 ||
            refreshError.status === 401;

          if (rejected) {
            auth.logout();
          }

          return throwError(() => refreshError);
        }),
        // If it works, send the original request again with the new token.
        switchMap(response => next(withToken(request, response.accessToken)))
      );
    })
  );
};

function withToken(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}