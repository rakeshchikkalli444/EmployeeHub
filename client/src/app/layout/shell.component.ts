import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatListModule } from '@angular/material/list';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatToolbarModule, MatSidenavModule, MatListModule, MatIconModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-toolbar color="primary" class="toolbar">
      <mat-icon>groups</mat-icon>
      <span class="brand">EmployeeHub</span>
      <span class="spacer"></span>
      <span class="user">{{ auth.user() }} <small>({{ auth.role() }})</small></span>
      <button mat-icon-button (click)="auth.logout()" aria-label="Log out" title="Log out">
        <mat-icon>logout</mat-icon>
      </button>
    </mat-toolbar>

    <mat-sidenav-container class="container">
      <mat-sidenav mode="side" opened class="sidenav">
        <mat-nav-list>
          <a mat-list-item routerLink="/dashboard" routerLinkActive="active"><mat-icon matListItemIcon>dashboard</mat-icon>Dashboard</a>
          <a mat-list-item routerLink="/employees" routerLinkActive="active"><mat-icon matListItemIcon>badge</mat-icon>Employees</a>
          <a mat-list-item routerLink="/departments" routerLinkActive="active"><mat-icon matListItemIcon>apartment</mat-icon>Departments</a>
        </mat-nav-list>
      </mat-sidenav>
      <mat-sidenav-content class="content">
        <router-outlet />
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: `
    .toolbar { position: sticky; top: 0; z-index: 2; gap: 8px; }
    .brand { font-weight: 500; }
    .spacer { flex: 1; }
    .user { font-size: 14px; }
    .container { height: calc(100vh - 64px); }
    .sidenav { width: 220px; }
    .content { padding: 24px; background: #f6f7fb; }
    .active { background: rgba(0, 0, 0, 0.06); }
  `
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
}
