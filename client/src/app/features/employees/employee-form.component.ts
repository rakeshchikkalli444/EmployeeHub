import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, map } from 'rxjs';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { DepartmentService, EmployeeService } from '../../core/api.services';
import { ProblemDetails, SaveEmployee } from '../../core/models';
import { maxFutureDays, notBlank } from '../../shared/validators';

@Component({
  selector: 'app-employee-form',
  imports: [ReactiveFormsModule, RouterLink, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatProgressBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-form.component.html',
  styles: `
    .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 0 16px; }
    .actions { display: flex; gap: 8px; justify-content: flex-end; }
    .server-error { color: #b3261e; margin: 0 0 16px; }
    mat-card { max-width: 900px; }
  `
})
export class EmployeeFormComponent implements OnInit {
  private readonly employees = inject(EmployeeService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  /** Route param :id, bound automatically. Undefined on /employees/new. */
  readonly id = input<string>();
  protected readonly isEdit = computed(() => !!this.id());

  protected readonly loading = signal(false);
  protected readonly serverError = signal<string | null>(null);
  private version: string | undefined;

  protected readonly departments = toSignal(inject(DepartmentService).getAll(), { initialValue: [] });
  protected readonly managers = toSignal(
    this.employees.search({ page: 1, pageSize: 100, sortBy: 'name' }).pipe(map(r => r.items)),
    { initialValue: [] }
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    firstName: ['', [Validators.required, Validators.maxLength(100), notBlank]],
    lastName: ['', [Validators.required, Validators.maxLength(100), notBlank]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]],
    phone: ['', [Validators.maxLength(20), Validators.pattern(/^[0-9+\-\s()]*$/)]],
    jobTitle: ['', [Validators.required, Validators.maxLength(100), notBlank]],
    salary: [0, [Validators.required, Validators.min(0)]],
    hireDate: [new Date().toISOString().substring(0, 10), [Validators.required, maxFutureDays(90)]],
    departmentId: [0, [Validators.required, Validators.min(1)]],
    managerId: [null as number | null]
  });

  ngOnInit(): void {
    const id = this.id();
    if (!id) return;
    this.loading.set(true);
    this.employees.get(+id).subscribe({
      next: e => {
        this.version = e.version;
        this.form.patchValue({ ...e, phone: e.phone ?? '', hireDate: e.hireDate.substring(0, 10) });
        this.loading.set(false);
      },
      error: () => this.router.navigate(['/employees'])
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    const dto: SaveEmployee = { ...raw, phone: raw.phone || null, version: this.version };
    this.loading.set(true);
    this.serverError.set(null);

    const request$: Observable<unknown> = this.isEdit() ? this.employees.update(+this.id()!, dto) : this.employees.create(dto);
    request$.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.snackBar.open(this.isEdit() ? 'Employee updated' : 'Employee created', 'OK', { duration: 3000 });
        this.router.navigate(['/employees']);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.applyServerErrors(err.error as ProblemDetails);
      }
    });
  }

  /** Maps API ProblemDetails (400 field errors, 409 conflicts) back onto the form. */
  private applyServerErrors(problem: ProblemDetails | null): void {
    if (problem?.errors) {
      for (const [field, messages] of Object.entries(problem.errors)) {
        const key = field.charAt(0).toLowerCase() + field.slice(1);
        this.form.get(key)?.setErrors({ server: messages[0] });
      }
    }
    this.serverError.set(problem?.detail ?? problem?.title ?? 'Could not save the employee.');
  }

  error(field: string): string | null {
    const c = this.form.get(field);
    if (!c || !c.touched || !c.errors) return null;
    const e = c.errors;
    if (e['server']) return e['server'];
    if (e['required'] || e['blank']) return 'This field is required.';
    if (e['email']) return 'Enter a valid email address.';
    if (e['min']) return field === 'departmentId' ? 'Select a department.' : 'Must be 0 or more.';
    if (e['maxlength']) return `Maximum ${e['maxlength'].requiredLength} characters.`;
    if (e['pattern']) return 'Only digits, spaces and + - ( ) are allowed.';
    if (e['maxFutureDays']) return `Cannot be more than ${e['maxFutureDays'].days} days in the future.`;
    return 'Invalid value.';
  }
}
