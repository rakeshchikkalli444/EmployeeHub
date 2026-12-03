export type Role = 'Admin' | 'HR' | 'Viewer';

export interface AuthResponse {
  accessToken: string;
  expiresOn: string;
  refreshToken: string;
  userName: string;
  role: Role;
}

export interface Employee {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phone: string | null;
  jobTitle: string;
  salary: number;
  hireDate: string;
  departmentId: number;
  departmentName: string;
  managerId: number | null;
  managerName: string | null;
  version: string;
}

export interface SaveEmployee {
  firstName: string;
  lastName: string;
  email: string;
  phone: string | null;
  jobTitle: string;
  salary: number;
  hireDate: string;
  departmentId: number;
  managerId: number | null;
  version?: string;
}

export interface Department {
  id: number;
  name: string;
  description: string | null;
  employeeCount: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface EmployeeQuery {
  search?: string;
  departmentId?: number | null;
  sortBy?: string;
  descending?: boolean;
  page: number;
  pageSize: number;
}

export interface Dashboard {
  totalEmployees: number;
  totalDepartments: number;
  totalPayroll: number;
  hiredLast90Days: number;
  byDepartment: { department: string; headcount: number; averageSalary: number }[];
}

/** RFC 9457 ProblemDetails returned by the API for every error. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
