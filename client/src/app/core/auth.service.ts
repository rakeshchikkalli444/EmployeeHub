import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthResponse, Role } from './models';

const STORAGE_KEY = 'employeehub.auth';

/**
 * Holds the logged-in user as a signal so any component can react to login/logout.
 * Tokens are kept in localStorage for simplicity; the trade-off (XSS exposure vs an
 * HttpOnly cookie) is documented in the README.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly base = `${environment.apiUrl}/api/auth`;

  private readonly session = signal<AuthResponse | null>(this.load());

  readonly user = computed(() => this.session()?.userName ?? null);
  readonly role = computed<Role | null>(() => this.session()?.role ?? null);
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly canEdit = computed(() => this.hasRole('Admin', 'HR'));
  readonly isAdmin = computed(() => this.hasRole('Admin'));

  get accessToken(): string | null {
    return this.session()?.accessToken ?? null;
  }

  hasRole(...roles: Role[]): boolean {
    const role = this.session()?.role;
    return !!role && roles.includes(role);
  }

  login(userName: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.base}/login`, { userName, password })
      .pipe(tap(res => this.save(res)));
  }

  refresh(): Observable<AuthResponse> {
    const refreshToken = this.session()?.refreshToken ?? '';
    return this.http.post<AuthResponse>(`${this.base}/refresh`, { refreshToken })
      .pipe(tap(res => this.save(res)));
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.router.navigate(['/login']);
  }

  private save(res: AuthResponse): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(res));
    this.session.set(res);
  }

  private load(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as AuthResponse) : null;
    } catch {
      return null;
    }
  }
}
