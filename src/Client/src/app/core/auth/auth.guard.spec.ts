import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { environment } from '../../../environments/environment';
import { roleGuard } from './auth.guard';
import { UserRole } from './auth.models';
import { AuthService } from './auth.service';

describe('roleGuard', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
  });

  function signInAs(role: UserRole): void {
    TestBed.inject(AuthService).login({ userName: 'user', password: 'secret' }).subscribe();
    const expiresAt = new Date(Date.now() + 60_000).toISOString();
    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.apiUrl}/api/auth/login`)
      .flush({ accessToken: 'token', expiresAt, userName: 'user', role });
  }

  function runGuard(role: UserRole): boolean | UrlTree {
    return TestBed.runInInjectionContext(
      () =>
        roleGuard(role)({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot) as
          boolean | UrlTree,
    );
  }

  function urlOf(result: boolean | UrlTree): string {
    return TestBed.inject(Router).serializeUrl(result as UrlTree);
  }

  it('sends a signed-out user to login', () => {
    expect(urlOf(runGuard('Dispatcher'))).toBe('/login');
  });

  it('opens the page for the matching role', () => {
    signInAs('Dispatcher');

    expect(runGuard('Dispatcher')).toBeTrue();
  });

  it('sends a technician who opens the dispatcher page to their own screen', () => {
    signInAs('Technician');

    expect(urlOf(runGuard('Dispatcher'))).toBe('/technician');
  });
});
