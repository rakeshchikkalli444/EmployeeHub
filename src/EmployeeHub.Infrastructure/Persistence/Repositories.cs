using EmployeeHub.Application;
using EmployeeHub.Application.Common;
using EmployeeHub.Application.Departments;
using EmployeeHub.Application.Employees;
using EmployeeHub.Domain.Entities;
using EmployeeHub.Infrastructure.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeHub.Infrastructure.Persistence;

public class EmployeeRepository(AppDbContext db, IMemoryCache cache) : IEmployeeRepository
{
    public async Task<(List<Employee> Items, int Total)> SearchAsync(EmployeeQuery q, CancellationToken ct)
    {
        // IQueryable: filters, sort and paging are composed here and translated into ONE SQL query.
        IQueryable<Employee> query = db.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = $"%{q.Search.Trim()}%";   // parameterized by EF, so no SQL injection
            query = query.Where(e => EF.Functions.Like(e.FirstName + " " + e.LastName, term)
                                  || EF.Functions.Like(e.Email, term)
                                  || EF.Functions.Like(e.JobTitle, term));
        }
        if (q.DepartmentId is > 0)
            query = query.Where(e => e.DepartmentId == q.DepartmentId);

        query = (q.SortBy?.ToLowerInvariant(), q.Descending) switch
        {
            ("salary", false) => query.OrderBy(e => e.Salary),
            ("salary", true) => query.OrderByDescending(e => e.Salary),
            ("hiredate", false) => query.OrderBy(e => e.HireDate),
            ("hiredate", true) => query.OrderByDescending(e => e.HireDate),
            ("email", false) => query.OrderBy(e => e.Email),
            ("email", true) => query.OrderByDescending(e => e.Email),
            ("department", false) => query.OrderBy(e => e.Department!.Name).ThenBy(e => e.LastName),
            ("department", true) => query.OrderByDescending(e => e.Department!.Name).ThenBy(e => e.LastName),
            (_, true) => query.OrderByDescending(e => e.LastName).ThenByDescending(e => e.FirstName),
            _ => query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
        };

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(e => e.Department)
            .Include(e => e.Manager)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Employees.Include(e => e.Department).Include(e => e.Manager)
          .FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, int? excludeId, CancellationToken ct) =>
        db.Employees.AnyAsync(e => e.Email == email && e.Id != excludeId, ct);

    public Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken ct) =>
        db.Departments.AnyAsync(d => d.Id == departmentId, ct);

    public void Add(Employee employee) => db.Employees.Add(employee);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        CachedDepartmentService.Invalidate(cache);   // department head-counts changed
    }
}

public class DepartmentRepository(AppDbContext db) : IDepartmentRepository
{
    // Projection: SELECT only the needed columns plus a COUNT subquery, no N+1.
    public Task<List<DepartmentDto>> GetAllWithCountsAsync(CancellationToken ct) =>
        db.Departments.AsNoTracking()
          .OrderBy(d => d.Name)
          .Select(d => new DepartmentDto(d.Id, d.Name, d.Description, d.Employees.Count(e => e.IsActive)))
          .ToListAsync(ct);

    public Task<Department?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct) =>
        db.Departments.AnyAsync(d => d.Name.ToLower() == name.ToLower() && d.Id != excludeId, ct);

    public Task<bool> HasActiveEmployeesAsync(int id, CancellationToken ct) =>
        db.Employees.AnyAsync(e => e.DepartmentId == id, ct);

    public void Add(Department department) => db.Departments.Add(department);
    public void Remove(Department department) => db.Departments.Remove(department);
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

public class DashboardService(AppDbContext db) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(CancellationToken ct)
    {
        var since = DateTime.UtcNow.Date.AddDays(-90);
        var employees = db.Employees.AsNoTracking();

        var total = await employees.CountAsync(ct);
        var payroll = total == 0 ? 0 : await employees.SumAsync(e => e.Salary, ct);
        var recentHires = await employees.CountAsync(e => e.HireDate >= since, ct);
        var departments = await db.Departments.CountAsync(ct);

        // GROUP BY in the database (SELECT DepartmentId, COUNT(*), AVG(Salary) ... GROUP BY DepartmentId),
        // then attach department names from a small lookup.
        var groups = await employees
            .GroupBy(e => e.DepartmentId)
            .Select(g => new { DepartmentId = g.Key, Headcount = g.Count(), Average = g.Average(e => e.Salary) })
            .ToListAsync(ct);
        var names = await db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        var byDept = groups
            .Select(g => new DepartmentStat(names.GetValueOrDefault(g.DepartmentId, "Unknown"), g.Headcount, Math.Round(g.Average, 2)))
            .OrderByDescending(s => s.Headcount).ThenBy(s => s.Department)
            .ToList();

        return new DashboardDto(total, departments, payroll, recentHires, byDept);
    }
}
