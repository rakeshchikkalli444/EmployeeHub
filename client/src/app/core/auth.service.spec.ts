import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { AuthResponse } from './models';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const response: AuthResponse = {
    accessToken: 'jwt', expiresOn: new Date().toISOString(), refreshToken: 'refresh', userName: 'hr', role: 'HR'
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts logged out', () => {
    expect(service.isLoggedIn()).toBeFalse();
    expect(service.accessToken).toBeNull();
  });

  it('login stores the session and exposes role-based signals', () => {
    service.login('hr', 'Hr@12345').subscribe();
    const req = http.expectOne(r => r.url.endsWith('/api/auth/login'));
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ userName: 'hr', password: 'Hr@12345' });
    req.flush(response);

    expect(service.isLoggedIn()).toBeTrue();
    expect(service.user()).toBe('hr');
    expect(service.canEdit()).toBeTrue();
    expect(service.isAdmin()).toBeFalse();
    expect(localStorage.getItem('employeehub.auth')).toContain('jwt');
  });

  it('logout clears the session', () => {
    service.login('hr', 'x').subscribe();
    http.expectOne(r => r.url.endsWith('/api/auth/login')).flush(response);

    service.logout();

    expect(service.isLoggedIn()).toBeFalse();
    expect(localStorage.getItem('employeehub.auth')).toBeNull();
  });
});
