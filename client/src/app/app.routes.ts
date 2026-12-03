import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards';

/** Every feature is lazy-loaded, so the login page downloads only what it needs. */
export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login.component').then(m => m.LoginComponent) },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then(m => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', title: 'Dashboard', loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent) },
      { path: 'employees', title: 'Employees', loadComponent: () => import('./features/employees/employee-list.component').then(m => m.EmployeeListComponent) },
      {
        path: 'employees/new', title: 'New employee', canActivate: [roleGuard('Admin', 'HR')],
        loadComponent: () => import('./features/employees/employee-form.component').then(m => m.EmployeeFormComponent)
      },
      {
        path: 'employees/:id/edit', title: 'Edit employee', canActivate: [roleGuard('Admin', 'HR')],
        loadComponent: () => import('./features/employees/employee-form.component').then(m => m.EmployeeFormComponent)
      },
      { path: 'departments', title: 'Departments', loadComponent: () => import('./features/departments/departments.component').then(m => m.DepartmentsComponent) }
    ]
  },
  { path: '**', redirectTo: '' }
];
