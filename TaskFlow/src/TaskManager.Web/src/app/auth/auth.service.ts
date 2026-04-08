import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import type { AuthResponse, AuthUser, LoginRequest, RegisterRequest } from '../shared/models/auth.models';
import { AUTH_TOKEN_STORAGE_KEY, AUTH_USER_STORAGE_KEY } from './auth-storage.keys';

/**
 * Session state (JWT + user profile) with localStorage hydration; used by guards and HTTP interceptors.
 *
 * @remarks Persists across full page reloads so deep links and refresh keep the session without a
 * server-side session store (stateless API). Corrupt or partial storage is cleared on hydrate failure.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _token = signal<string | null>(null);
  private readonly _user = signal<AuthUser | null>(null);

  readonly isAuthenticated = computed(() => !!this._token());
  readonly currentUser = computed(() => this._user());

  constructor() {
    this.hydrateFromStorage();
  }

  login(body: LoginRequest): Observable<AuthResponse> {
    const url = `${environment.apiUrl}/api/auth/login`;
    return this.http.post<AuthResponse>(url, body).pipe(tap((r) => this.persistAuth(r)));
  }

  register(body: RegisterRequest): Observable<AuthResponse> {
    const url = `${environment.apiUrl}/api/auth/register`;
    return this.http.post<AuthResponse>(url, body).pipe(tap((r) => this.persistAuth(r)));
  }

  /** Clears session only — used by HTTP interceptor on 401; does not navigate. */
  clearSession(): void {
    localStorage.removeItem(AUTH_TOKEN_STORAGE_KEY);
    localStorage.removeItem(AUTH_USER_STORAGE_KEY);
    this._token.set(null);
    this._user.set(null);
  }

  logout(): void {
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  private hydrateFromStorage(): void {
    const token = localStorage.getItem(AUTH_TOKEN_STORAGE_KEY);
    const raw = localStorage.getItem(AUTH_USER_STORAGE_KEY);
    if (!token || !raw) {
      return;
    }
    try {
      const user = JSON.parse(raw) as AuthUser;
      if (user?.userId && user?.email) {
        this._token.set(token);
        this._user.set(user);
      }
    } catch {
      this.clearSession();
    }
  }

  private persistAuth(response: AuthResponse): void {
    const user: AuthUser = {
      userId: response.userId,
      email: response.email,
      name: response.name,
    };
    localStorage.setItem(AUTH_TOKEN_STORAGE_KEY, response.token);
    localStorage.setItem(AUTH_USER_STORAGE_KEY, JSON.stringify(user));
    this._token.set(response.token);
    this._user.set(user);
  }
}
