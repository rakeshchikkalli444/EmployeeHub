import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { authGuard, roleGuard } from './guards';

describe('route guards', () => {
  let loggedIn = false;
  let role: string | null = null;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            isLoggedIn: () => loggedIn,
            hasRole: (...roles: string[]) => !!role && roles.includes(role)
          }
        }
      ]
    });
  });

  const run = (guard: typeof authGuard, url = '/employees') =>
    TestBed.runInInjectionContext(() => guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot));

  it('authGuard redirects anonymous users to login with returnUrl', () => {
    loggedIn = false;
    const result = run(authGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/login?returnUrl=%2Femployees');
  });

  it('authGuard allows logged-in users', () => {
    loggedIn = true;
    expect(run(authGuard)).toBeTrue();
  });

  it('roleGuard blocks a Viewer from Admin/HR pages', () => {
    role = 'Viewer';
    const result = run(roleGuard('Admin', 'HR')) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/employees');
  });

  it('roleGuard allows HR', () => {
    role = 'HR';
    expect(run(roleGuard('Admin', 'HR'))).toBeTrue();
  });
});
