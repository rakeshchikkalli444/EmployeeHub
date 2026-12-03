import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, filter, switchMap } from 'rxjs';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../core/auth.service';
import { DepartmentService } from '../../core/api.services';
import { Department } from '../../core/models';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog.component';
import { notBlank } from '../../shared/validators';

@Component({
  selector: 'app-departments',
  imports: [ReactiveFormsModule, MatCardModule, MatTableModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Departments</h1>

    @if (auth.isAdmin()) {
      <mat-card class="editor">
        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="save()" class="row">
            <mat-form-field appearance="outline">
              <mat-label>Name</mat-label>
              <input matInput formControlName="name" />
            </mat-form-field>
            <mat-form-field appearance="outline" class="grow">
              <mat-label>Description</mat-label>
              <input matInput formControlName="description" />
            </mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">{{ editingId() ? 'Update' : 'Add' }}</button>
            @if (editingId()) { <button mat-button type="button" (click)="reset()">Cancel</button> }
          </form>
        </mat-card-content>
      </mat-card>
    }

    <table mat-table [dataSource]="departments()" class="mat-elevation-z1">
      <ng-container matColumnDef="name">
        <th mat-header-cell *matHeaderCellDef>Name</th>
        <td mat-cell *matCellDef="let d">{{ d.name }}</td>
      </ng-container>
      <ng-container matColumnDef="description">
        <th mat-header-cell *matHeaderCellDef>Description</th>
        <td mat-cell *matCellDef="let d">{{ d.description }}</td>
      </ng-container>
      <ng-container matColumnDef="employeeCount">
        <th mat-header-cell *matHeaderCellDef>Employees</th>
        <td mat-cell *matCellDef="let d">{{ d.employeeCount }}</td>
      </ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef></th>
        <td mat-cell *matCellDef="let d" class="actions">
          @if (auth.isAdmin()) {
            <button mat-icon-button (click)="edit(d)" aria-label="Edit" title="Edit"><mat-icon>edit</mat-icon></button>
            <button mat-icon-button (click)="remove(d)" aria-label="Delete" title="Delete"><mat-icon>delete</mat-icon></button>
          }
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
    </table>
  `,
  styles: `
    .editor { margin-bottom: 16px; }
    .row { display: flex; gap: 12px; align-items: baseline; flex-wrap: wrap; }
    .grow { flex: 1; min-width: 240px; }
    table { width: 100%; background: #fff; }
    .actions { text-align: right; white-space: nowrap; }
  `
})
export class DepartmentsComponent implements OnInit {
  private readonly api = inject(DepartmentService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  protected readonly columns = ['name', 'description', 'employeeCount', 'actions'];
  protected readonly departments = signal<Department[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(100), notBlank]],
    description: ['', Validators.maxLength(500)]
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getAll().subscribe(d => this.departments.set(d));
  }

  edit(d: Department): void {
    this.editingId.set(d.id);
    this.form.setValue({ name: d.name, description: d.description ?? '' });
  }

  reset(): void {
    this.editingId.set(null);
    this.form.reset();
  }

  save(): void {
    const { name, description } = this.form.getRawValue();
    const dto = { name, description: description || null };
    const id = this.editingId();
    const request$: Observable<unknown> = id ? this.api.update(id, dto) : this.api.create(dto);
    request$.subscribe(() => {
      this.snackBar.open(id ? 'Department updated' : 'Department added', 'OK', { duration: 3000 });
      this.reset();
      this.load();
    });
  }

  remove(d: Department): void {
    this.dialog.open(ConfirmDialogComponent, { data: { title: 'Delete department', message: `Delete ${d.name}?`, confirmText: 'Delete' } })
      .afterClosed()
      .pipe(filter(Boolean), switchMap(() => this.api.delete(d.id)))
      .subscribe(() => {
        this.snackBar.open('Department deleted', 'OK', { duration: 3000 });
        this.load();
      });
  }
}
