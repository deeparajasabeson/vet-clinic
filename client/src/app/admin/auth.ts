import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, finalize, Observable, shareReplay, switchMap, tap, throwError } from 'rxjs';

export type Role = 'Admin' | 'Staff';

interface Session {
  accessToken: string;
  username: string;
  role: Role;
}

/**
 * The access token lives only in memory, so a script cannot read it from storage.
 * After a reload, the HttpOnly refresh cookie is used to get a new one.
 */
@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(null);
  private refreshing: Observable<Session> | null = null;

  readonly username = computed(() => this.session()?.username ?? '');
  readonly isAdmin = computed(() => this.session()?.role === 'Admin');

  get token() {
    return this.session()?.accessToken;
  }

  login(username: string, password: string) {
    return this.http
      .post<Session>('/api/auth/login', { username, password })
      .pipe(tap((s) => this.session.set(s)));
  }

  /** Requests that arrive together share one refresh, because each refresh token works once. */
  refresh() {
    return (this.refreshing ??= this.http.post<Session>('/api/auth/refresh', {}).pipe(
      tap({ next: (s) => this.session.set(s), error: () => this.session.set(null) }),
      finalize(() => (this.refreshing = null)),
      shareReplay(1),
    ));
  }

  logout() {
    return this.http.post<void>('/api/auth/logout', {}).pipe(tap(() => this.session.set(null)));
  }
}

/** Adds the token to admin calls and, if it has expired, renews it and retries once. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/admin/')) return next(request);

  const auth = inject(Auth);
  const send = () =>
    next(auth.token ? request.clone({ setHeaders: { Authorization: `Bearer ${auth.token}` } }) : request);

  return send().pipe(
    catchError((error: HttpErrorResponse) =>
      error.status === 401 ? auth.refresh().pipe(switchMap(send)) : throwError(() => error),
    ),
  );
};
