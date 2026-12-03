using EmployeeHub.Application.Departments;
using EmployeeHub.Application.Employees;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeHub.Application;

public record DepartmentStat(string Department, int Headcount, decimal AverageSalary);
public record DashboardDto(int TotalEmployees, int TotalDepartments, decimal TotalPayroll,
    int HiredLast90Days, IReadOnlyList<DepartmentStat> ByDepartment);

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken ct);
}

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<DepartmentService>();   // wrapped by a caching decorator in Infrastructure
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
