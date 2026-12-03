import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Dashboard, Department, Employee, EmployeeQuery, PagedResult, SaveEmployee } from './models';

@Injectable({ providedIn: 'root' })
export class EmployeeService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/employees`;

  search(q: EmployeeQuery): Observable<PagedResult<Employee>> {
    let params = new HttpParams().set('page', q.page).set('pageSize', q.pageSize);
    if (q.search) params = params.set('search', q.search);
    if (q.departmentId) params = params.set('departmentId', q.departmentId);
    if (q.sortBy) params = params.set('sortBy', q.sortBy).set('descending', !!q.descending);
    return this.http.get<PagedResult<Employee>>(this.url, { params });
  }

  get(id: number): Observable<Employee> {
    return this.http.get<Employee>(`${this.url}/${id}`);
  }

  create(dto: SaveEmployee): Observable<Employee> {
    return this.http.post<Employee>(this.url, dto);
  }

  update(id: number, dto: SaveEmployee): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, dto);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class DepartmentService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/departments`;

  getAll(): Observable<Department[]> {
    return this.http.get<Department[]>(this.url);
  }

  create(dto: { name: string; description: string | null }): Observable<Department> {
    return this.http.post<Department>(this.url, dto);
  }

  update(id: number, dto: { name: string; description: string | null }): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, dto);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);

  get(): Observable<Dashboard> {
    return this.http.get<Dashboard>(`${environment.apiUrl}/api/dashboard`);
  }
}
