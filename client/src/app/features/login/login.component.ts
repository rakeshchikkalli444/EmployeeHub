import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatProgressBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <mat-card class="card">
        @if (loading()) { <mat-progress-bar mode="indeterminate" /> }
        <mat-card-header>
          <mat-card-title>EmployeeHub</mat-card-title>
          <mat-card-subtitle>Sign in to continue</mat-card-subtitle>
        </mat-card-header>
        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="submit()">
            <mat-form-field appearance="outline">
              <mat-label>Username</mat-label>
              <input matInput formControlName="userName" autocomplete="username" />
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Password</mat-label>
              <input matInput type="password" formControlName="password" autocomplete="current-password" />
            </mat-form-field>
            @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
            <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || loading()">Sign in</button>
          </form>

          <div class="demo">
            <strong>Demo accounts</strong>
            <button mat-stroked-button type="button" (click)="fill('admin', 'Admin@123')">Admin</button>
            <button mat-stroked-button type="button" (click)="fill('hr', 'Hr@12345')">HR</button>
            <button mat-stroked-button type="button" (click)="fill('viewer', 'Viewer@123')">Viewer</button>
          </div>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: `
    .page { min-height: 100vh; display: grid; place-items: center; background: linear-gradient(135deg, #e3ecff, #f6f7fb); }
    .card { width: 380px; max-width: 92vw; }
    form { display: flex; flex-direction: column; margin-top: 16px; }
    .error { color: #b3261e; margin: 0 0 12px; }
    .demo { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; margin-top: 20px; font-size: 13px; }
  `
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Bound from the ?returnUrl= query param thanks to withComponentInputBinding(). */
  readonly returnUrl = input<string>();

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', Validators.required],
    password: ['', Validators.required]
  });

  fill(userName: string, password: string): void {
    this.form.setValue({ userName, password });
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set(null);
    const { userName, password } = this.form.getRawValue();
    this.auth.login(userName, password).subscribe({
      next: () => this.router.navigateByUrl(this.returnUrl() || '/dashboard'),
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.error.set(err.status === 401 ? 'Invalid username or password.' : 'Login failed. Please try again.');
      }
    });
  }
}
