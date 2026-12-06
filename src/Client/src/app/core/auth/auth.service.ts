import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse } from './auth.models';

const sessionKey = 'fieldEvents.session';

/**
 * Holds the signed-in user. The token lives in sessionStorage: it survives a page reload but not closing the tab,
 * and the Server keeps it short-lived.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<LoginResponse | null>(readSession());

  readonly userName = computed(() => this.session()?.userName ?? null);
  readonly role = computed(() => this.session()?.role ?? null);

  /** Each user type has its own screen. */
  readonly homePath = computed(() => (this.role() === 'Technician' ? '/technician' : '/events'));
  readonly isLoggedIn = computed(() => {
    const session = this.session();
    return session !== null && new Date(session.expiresAt) > new Date();
  });

  token(): string | null {
    return this.isLoggedIn() ? this.session()!.accessToken : null;
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/api/auth/login`, request).pipe(
      tap((session) => {
        sessionStorage.setItem(sessionKey, JSON.stringify(session));
        this.session.set(session);
      }),
    );
  }

  logout(): void {
    sessionStorage.removeItem(sessionKey);
    this.session.set(null);
  }
}

function readSession(): LoginResponse | null {
  const stored = sessionStorage.getItem(sessionKey);
  return stored ? (JSON.parse(stored) as LoginResponse) : null;
}
