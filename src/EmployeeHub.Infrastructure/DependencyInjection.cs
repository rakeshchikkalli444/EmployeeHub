using EmployeeHub.Application;
using EmployeeHub.Application.Auth;
using EmployeeHub.Application.Departments;
using EmployeeHub.Application.Employees;
using EmployeeHub.Domain.Entities;
using EmployeeHub.Infrastructure.Auth;
using EmployeeHub.Infrastructure.Caching;
using EmployeeHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o =>
            o.UseSqlite(config.GetConnectionString("Default") ?? "Data Source=employeehub.db"));

        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));

        // Scoped = one instance per HTTP request, same lifetime as the DbContext they use.
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddMemoryCache();
        services.AddScoped<IDepartmentService, CachedDepartmentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuthService, AuthService>();
        // Singleton is safe: stateless, only reads options.
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
        return services;
    }
}
