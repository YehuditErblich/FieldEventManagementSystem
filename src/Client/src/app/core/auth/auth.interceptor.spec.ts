import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  const apiUrl = `${environment.apiUrl}/api/events`;
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => httpTesting.verify());

  function signIn(): void {
    auth.login({ userName: 'dispatcher', password: 'secret' }).subscribe();
    const expiresAt = new Date(Date.now() + 60_000).toISOString();
    httpTesting
      .expectOne(`${environment.apiUrl}/api/auth/login`)
      .flush({ accessToken: 'token-1', expiresAt, userName: 'dispatcher', role: 'Dispatcher' });
  }

  it('adds the bearer token to API calls when signed in', () => {
    signIn();

    http.get(apiUrl).subscribe();

    expect(httpTesting.expectOne(apiUrl).request.headers.get('Authorization')).toBe(
      'Bearer token-1',
    );
  });

  it('does not send the token to other hosts', () => {
    signIn();

    http.get('https://example.org/data').subscribe();

    expect(
      httpTesting.expectOne('https://example.org/data').request.headers.has('Authorization'),
    ).toBeFalse();
  });

  it('signs out when the Server rejects the token', () => {
    signIn();

    http.get(apiUrl).subscribe({ error: () => undefined });
    httpTesting.expectOne(apiUrl).flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBeFalse();
  });
});
