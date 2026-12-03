import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, filter, map, of, switchMap, tap } from 'rxjs';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../core/auth.service';
import { DepartmentService, EmployeeService } from '../../core/api.services';
import { Employee, EmployeeQuery, PagedResult } from '../../core/models';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog.component';

@Component({
  selector: 'app-employee-list',
  imports: [
    ReactiveFormsModule, RouterLink, CurrencyPipe, DatePipe, MatTableModule, MatSortModule, MatPaginatorModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-list.component.html',
  styleUrl: './employee-list.component.scss'
})
export class EmployeeListComponent {
  private readonly employees = inject(EmployeeService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly departments = toSignal(inject(DepartmentService).getAll(), { initialValue: [] });
  protected readonly columns = ['name', 'email', 'jobTitle', 'department', 'salary', 'hireDate', 'actions'];

  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly departmentControl = new FormControl<number | null>(null);

  /** All list state lives in one signal; any change triggers a new request. */
  protected readonly query = signal<EmployeeQuery>({ page: 1, pageSize: 10, sortBy: 'name', descending: false });
  protected readonly loading = signal(false);
  protected readonly result = signal<PagedResult<Employee>>({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 0 });

  constructor() {
    // Search box: wait until the user stops typing for 300 ms, ignore repeats, then reset to page 1.
    this.searchControl.valueChanges.pipe(
      debounceTime(300),
      map(v => v.trim()),
      distinctUntilChanged(),
      takeUntilDestroyed()
    ).subscribe(search => this.query.update(q => ({ ...q, search, page: 1 })));

    this.departmentControl.valueChanges.pipe(takeUntilDestroyed())
      .subscribe(departmentId => this.query.update(q => ({ ...q, departmentId, page: 1 })));

    // switchMap cancels the previous HTTP call if the query changes before it returns (no stale results).
    toObservable(this.query).pipe(
      tap(() => this.loading.set(true)),
      switchMap(q => this.employees.search(q).pipe(catchError(() => of(null)))),
      takeUntilDestroyed()
    ).subscribe(res => {
      this.loading.set(false);
      if (res) this.result.set(res);
    });
  }

  onSort(sort: Sort): void {
    this.query.update(q => ({ ...q, sortBy: sort.direction ? sort.active : 'name', descending: sort.direction === 'desc', page: 1 }));
  }

  onPage(e: PageEvent): void {
    this.query.update(q => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }

  clearFilters(): void {
    this.searchControl.setValue('');
    this.departmentControl.setValue(null);
  }

  remove(employee: Employee): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Delete employee', message: `Delete ${employee.fullName}? This cannot be undone from the UI.`, confirmText: 'Delete' }
    }).afterClosed().pipe(
      filter(Boolean),
      switchMap(() => this.employees.delete(employee.id)),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(() => {
      this.snackBar.open(`${employee.fullName} deleted`, 'OK', { duration: 3000 });
      this.query.update(q => ({ ...q }));   // reload current page
    });
  }
}
