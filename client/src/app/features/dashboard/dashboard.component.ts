import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { DashboardService } from '../../core/api.services';

@Component({
  selector: 'app-dashboard',
  imports: [MatCardModule, MatProgressBarModule, CurrencyPipe, DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Dashboard</h1>
    @if (data(); as d) {
      <div class="tiles">
        <mat-card class="tile"><span class="label">Employees</span><span class="value">{{ d.totalEmployees }}</span></mat-card>
        <mat-card class="tile"><span class="label">Departments</span><span class="value">{{ d.totalDepartments }}</span></mat-card>
        <mat-card class="tile"><span class="label">Annual payroll</span><span class="value">{{ d.totalPayroll | currency: 'INR' : 'symbol' : '1.0-0' }}</span></mat-card>
        <mat-card class="tile"><span class="label">Hired in last 90 days</span><span class="value">{{ d.hiredLast90Days }}</span></mat-card>
      </div>

      <mat-card class="panel">
        <mat-card-header><mat-card-title>Headcount by department</mat-card-title></mat-card-header>
        <mat-card-content>
          @for (row of d.byDepartment; track row.department) {
            <div class="bar-row">
              <span class="dept">{{ row.department }}</span>
              <div class="track"><div class="bar" [style.width.%]="(row.headcount / maxHeadcount()) * 100"></div></div>
              <span class="count">{{ row.headcount }}</span>
              <span class="avg">avg {{ row.averageSalary | number: '1.0-0' }}</span>
            </div>
          } @empty {
            <p>No employees yet.</p>
          }
        </mat-card-content>
      </mat-card>
    } @else {
      <mat-progress-bar mode="indeterminate" />
    }
  `,
  styles: `
    .tiles { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 16px; margin-bottom: 24px; }
    .tile { padding: 20px; display: flex; flex-direction: column; gap: 8px; }
    .label { color: #5f6368; font-size: 13px; }
    .value { font-size: 28px; font-weight: 500; }
    .panel { padding: 8px; }
    .bar-row { display: grid; grid-template-columns: 160px 1fr 40px 140px; align-items: center; gap: 12px; margin: 10px 0; }
    .track { background: #e8eaf6; border-radius: 4px; height: 14px; overflow: hidden; }
    .bar { background: #3f51b5; height: 100%; border-radius: 4px; }
    .count { text-align: right; font-weight: 500; }
    .avg { color: #5f6368; font-size: 13px; }
  `
})
export class DashboardComponent {
  /** toSignal subscribes and unsubscribes automatically, so there is no manual subscription. */
  protected readonly data = toSignal(inject(DashboardService).get());
  protected readonly maxHeadcount = computed(() => Math.max(1, ...(this.data()?.byDepartment.map(d => d.headcount) ?? [1])));
}
