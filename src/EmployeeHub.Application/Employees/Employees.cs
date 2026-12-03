using EmployeeHub.Application.Common;
using EmployeeHub.Domain.Entities;
using FluentValidation;

namespace EmployeeHub.Application.Employees;

public record EmployeeDto(
    int Id, string FirstName, string LastName, string FullName, string Email, string? Phone,
    string JobTitle, decimal Salary, DateTime HireDate,
    int DepartmentId, string DepartmentName, int? ManagerId, string? ManagerName, Guid Version);

public record CreateEmployeeDto(
    string FirstName, string LastName, string Email, string? Phone, string JobTitle,
    decimal Salary, DateTime HireDate, int DepartmentId, int? ManagerId);

public record UpdateEmployeeDto(
    string FirstName, string LastName, string Email, string? Phone, string JobTitle,
    decimal Salary, DateTime HireDate, int DepartmentId, int? ManagerId, Guid Version);

/// <summary>Defined in Application, implemented in Infrastructure (Dependency Inversion).</summary>
public interface IEmployeeRepository
{
    Task<(List<Employee> Items, int Total)> SearchAsync(EmployeeQuery query, CancellationToken ct);
    Task<Employee?> GetByIdAsync(int id, CancellationToken ct);
    Task<bool> EmailExistsAsync(string email, int? excludeId, CancellationToken ct);
    Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken ct);
    void Add(Employee employee);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> SearchAsync(EmployeeQuery query, CancellationToken ct);
    Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct);
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct);
    Task UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

/// <summary>Business rules and mapping. No HTTP types, no EF queries.</summary>
public class EmployeeService(IEmployeeRepository repo) : IEmployeeService
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<EmployeeDto>> SearchAsync(EmployeeQuery query, CancellationToken ct)
    {
        var safe = query with
        {
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, MaxPageSize)
        };
        var (items, total) = await repo.SearchAsync(safe, ct);
        return new PagedResult<EmployeeDto>(items.Select(ToDto).ToList(), total, safe.Page, safe.PageSize);
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct) =>
        ToDto(await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Employee {id} was not found."));

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct)
    {
        var email = Normalize(dto.Email);
        await EnsureValidAsync(email, null, dto.DepartmentId, ct);

        var entity = new Employee
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            Phone = dto.Phone?.Trim(),
            JobTitle = dto.JobTitle.Trim(),
            Salary = dto.Salary,
            HireDate = dto.HireDate.Date,
            DepartmentId = dto.DepartmentId,
            ManagerId = dto.ManagerId
        };
        repo.Add(entity);
        await repo.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Employee {id} was not found.");

        // Optimistic concurrency: reject the save if someone else changed the row after the client loaded it.
        if (entity.Version != dto.Version)
            throw new ConflictException("This employee was modified by another user. Reload and try again.");
        if (dto.ManagerId == id)
            throw new ConflictException("An employee cannot be their own manager.");

        var email = Normalize(dto.Email);
        await EnsureValidAsync(email, id, dto.DepartmentId, ct);

        entity.FirstName = dto.FirstName.Trim();
        entity.LastName = dto.LastName.Trim();
        entity.Email = email;
        entity.Phone = dto.Phone?.Trim();
        entity.JobTitle = dto.JobTitle.Trim();
        entity.Salary = dto.Salary;
        entity.HireDate = dto.HireDate.Date;
        entity.DepartmentId = dto.DepartmentId;
        entity.ManagerId = dto.ManagerId;
        entity.Version = Guid.NewGuid();
        await repo.SaveChangesAsync(ct);   // EF change tracking generates the UPDATE
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Employee {id} was not found.");
        entity.IsActive = false;            // soft delete keeps history for audit
        await repo.SaveChangesAsync(ct);
    }

    private async Task EnsureValidAsync(string email, int? excludeId, int departmentId, CancellationToken ct)
    {
        if (await repo.EmailExistsAsync(email, excludeId, ct))
            throw new ConflictException($"Email {email} already exists.");
        if (!await repo.DepartmentExistsAsync(departmentId, ct))
            throw new NotFoundException($"Department {departmentId} was not found.");
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static EmployeeDto ToDto(Employee e) => new(
        e.Id, e.FirstName, e.LastName, e.FullName, e.Email, e.Phone, e.JobTitle, e.Salary, e.HireDate,
        e.DepartmentId, e.Department?.Name ?? "", e.ManagerId, e.Manager?.FullName, e.Version);
}

/// <summary>Input validation (shape of the data). Business rules such as
/// "email must be unique" live in the service because they need the database.</summary>
public class CreateEmployeeValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(20).Matches(@"^[0-9+\-\s()]*$").When(x => x.Phone is not null);
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Salary).GreaterThanOrEqualTo(0).LessThan(100_000_000);
        RuleFor(x => x.HireDate).LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddDays(90))
            .WithMessage("Hire date cannot be more than 90 days in the future.");
        RuleFor(x => x.DepartmentId).GreaterThan(0);
    }
}

public class UpdateEmployeeValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(20).Matches(@"^[0-9+\-\s()]*$").When(x => x.Phone is not null);
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Salary).GreaterThanOrEqualTo(0).LessThan(100_000_000);
        RuleFor(x => x.DepartmentId).GreaterThan(0);
        RuleFor(x => x.Version).NotEmpty();
    }
}
