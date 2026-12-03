# EmployeeHub — Angular + .NET 9 Full-Stack Employee Management

[![CI](../../actions/workflows/ci.yml/badge.svg)](../../actions/workflows/ci.yml)
[![Deploy](../../actions/workflows/deploy-client.yml/badge.svg)](../../actions/workflows/deploy-client.yml)

A production-style employee management system built with **Angular 19** and **ASP.NET Core 9 Web API** using **Clean Architecture**, **EF Core**, **JWT role-based security**, automated tests and **Git-based CI/CD**.

> **Live demo:** https://rakeshchikkalli444.github.io/EmployeeHub/  ·  **API docs (Swagger):** https://employeehub-api-cdyh.onrender.com/swagger
>
> Demo logins: `admin / Admin@123` (full access) · `hr / Hr@12345` (create/edit) · `viewer / Viewer@123` (read-only)
>
> The free API host sleeps when idle, so the first request can take about 30–50 seconds.

---

## Features

| Area | What is implemented |
|---|---|
| Employees | Full CRUD, server-side **search, filter, sort and paging**, manager (self-reference), soft delete |
| Departments | CRUD with employee counts; delete is blocked while employees exist |
| Dashboard | Headcount, payroll, recent hires, per-department stats (SQL `GROUP BY`) |
| Security | JWT access token + **rotating refresh token**, roles (Admin / HR / Viewer), password hashing, login **rate limiting**, CORS allow-list |
| Reliability | Global exception handler → RFC 9457 **ProblemDetails**, FluentValidation, **optimistic concurrency** (409 on stale edits), health check `/health`, correlation-id logging |
| Performance | `AsNoTracking`, projections, indexes (incl. filtered unique index), **caching decorator** with invalidation, `switchMap` cancels stale HTTP calls, lazy-loaded routes, OnPush |
| Testing | 18 xUnit unit tests (Moq), 11 integration tests (`WebApplicationFactory`), 11 Angular tests (Jasmine/Karma) |
| DevOps | GitHub Actions CI, GitHub Pages deploy, Dockerfile, Render blueprint, Azure DevOps YAML equivalent |

## Architecture

```
 Angular 19 (GitHub Pages)                         ASP.NET Core 9 API (Docker on Render)
 ┌──────────────────────────────┐   HTTPS + JWT    ┌────────────────────────────────────────────┐
 │ Standalone components        │ ───────────────► │ Api            Controllers, middleware,    │
 │ Signals + RxJS               │                  │                exception handler, auth     │
 │ Functional guards            │ ◄─────────────── │ Application    Services, DTOs, validators, │
 │ Functional interceptors      │   JSON / Problem │                repository interfaces       │
 │ Reactive forms, Material     │   Details        │ Infrastructure EF Core DbContext, repos,   │
 └──────────────────────────────┘                  │                JWT, caching, seeding       │
                                                   │ Domain         Entities (no dependencies)  │
                                                   └───────────────────────┬────────────────────┘
                                                                           ▼
                                                                SQLite (EF Core migrations)
```

Dependencies point **inwards**: `Api → Infrastructure → Application → Domain`. The Application layer defines `IEmployeeRepository`; Infrastructure implements it (Dependency Inversion), so services are unit-tested with mocks.

**Request flow — “Save employee”:** Angular form valid → `EmployeeService.create()` → `authInterceptor` adds `Bearer` token → `POST /api/employees` → CORS → rate limiter → JWT authentication → `[Authorize(Roles="Admin,HR")]` → `ValidationFilter` (400 if invalid) → `EmployeesController` → `EmployeeService` (business rules: unique email, department exists) → `EmployeeRepository` → EF Core `SaveChangesAsync` (audit fields set) → SQL `INSERT` → `201 Created` + `Location` header → snackbar + navigate.

## Project structure

```
EmployeeHub/
├── src/
│   ├── EmployeeHub.Domain/          Entities: Employee, Department, AppUser
│   ├── EmployeeHub.Application/     Services, DTOs, FluentValidation, interfaces
│   ├── EmployeeHub.Infrastructure/  AppDbContext, migrations, repositories, JWT, caching, seeder
│   └── EmployeeHub.Api/             Program.cs, controllers, GlobalExceptionHandler, middleware
├── tests/
│   ├── EmployeeHub.UnitTests/       Service + validator tests (xUnit, Moq)
│   └── EmployeeHub.IntegrationTests/ Full HTTP pipeline tests (WebApplicationFactory)
├── client/                          Angular 19 app (core/, features/, layout/, shared/)
├── database/sqlserver-practice.sql  Same schema in SQL Server + interview queries & stored procedures
├── .github/workflows/               ci.yml, deploy-client.yml
├── Dockerfile, render.yaml          API container + Render deployment blueprint
└── azure-pipelines.yml              Equivalent Azure DevOps pipeline
```

## Run locally

Prerequisites: .NET 9 SDK, Node 20+.

```bash
# 1. API → http://localhost:5080/swagger  (creates and seeds employeehub.db on first run)
cd src/EmployeeHub.Api
dotnet run --launch-profile http   # or: dotnet run --urls http://localhost:5080

# 2. Angular → http://localhost:4200
cd client
npm install
npm start

# Tests
dotnet test
cd client && npm test
```

> The development JWT key is in `appsettings.Development.json`. In production it comes from the `Jwt__Key` environment variable and is never committed.

## API endpoints

| Method | Route | Roles |
|---|---|---|
| POST | `/api/auth/login`, `/api/auth/refresh` | anonymous (rate-limited) |
| GET | `/api/employees?search=&departmentId=&sortBy=&descending=&page=&pageSize=` | any user |
| GET | `/api/employees/{id}` | any user |
| POST / PUT | `/api/employees`, `/api/employees/{id}` | Admin, HR |
| DELETE | `/api/employees/{id}` (soft delete) | Admin |
| GET | `/api/departments` | any user (cached) |
| POST / PUT / DELETE | `/api/departments[/{id}]` | Admin |
| GET | `/api/dashboard` | any user |
| GET | `/health` | anonymous |

## Deployment (Git-based: push to `main` = deploy)

| Part | Where | How |
|---|---|---|
| CI | GitHub Actions | `ci.yml` builds and tests .NET and Angular on every push and PR |
| Angular | GitHub Pages | `deploy-client.yml` builds with the right `base-href`, injects `API_URL`, publishes |
| API | Render (free, Docker) | `render.yaml` blueprint; Render rebuilds the `Dockerfile` on every push |

Note: the free host has no persistent disk, so the SQLite demo database is re-seeded when the service restarts. Data written in the demo can reset, which is intended for a demo.

## Design decisions and trade-offs (interview talking points)

- **Repository + service layers:** controllers stay HTTP-only, business rules are unit-testable, and data access can be swapped.
- **SQLite instead of SQL Server:** it gives free, zero-config hosting. EF Core keeps the code provider-agnostic: switching means `UseSqlServer(...)` and regenerating migrations. The SQL Server version of the schema is in `database/`.
- **Soft delete + filtered unique index:** keeps history, and a deleted employee's email can be reused.
- **Optimistic concurrency (`Version` GUID):** two HR users editing the same person produces a clear 409, not a silent overwrite.
- **Tokens in localStorage:** simple for an SPA on a different domain. The trade-off is XSS exposure; mitigations are short-lived access tokens, refresh rotation and Angular's built-in output sanitisation. An HttpOnly cookie with a BFF is the stricter alternative.
- **Caching decorator:** adds caching to `DepartmentService` without modifying it (Open/Closed). Writes invalidate the cache.
- **Server-side paging:** the API never returns unbounded lists (`pageSize` is clamped to 100).

## Possible next steps

Azure SQL + App Service, Serilog to Application Insights, SignalR notifications, NgRx/SignalStore, Playwright E2E tests, audit-history screen.
