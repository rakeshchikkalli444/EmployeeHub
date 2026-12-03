using EmployeeHub.Application.Common;
using EmployeeHub.Domain.Entities;
using FluentValidation;

namespace EmployeeHub.Application.Departments;

public record DepartmentDto(int Id, string Name, string? Description, int EmployeeCount);
public record SaveDepartmentDto(string Name, string? Description);

public interface IDepartmentRepository
{
    Task<List<DepartmentDto>> GetAllWithCountsAsync(CancellationToken ct);
    Task<Department?> GetByIdAsync(int id, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct);
    Task<bool> HasActiveEmployeesAsync(int id, CancellationToken ct);
    void Add(Department department);
    void Remove(Department department);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IDepartmentService
{
    Task<List<DepartmentDto>> GetAllAsync(CancellationToken ct);
    Task<DepartmentDto> CreateAsync(SaveDepartmentDto dto, CancellationToken ct);
    Task UpdateAsync(int id, SaveDepartmentDto dto, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class DepartmentService(IDepartmentRepository repo) : IDepartmentService
{
    public Task<List<DepartmentDto>> GetAllAsync(CancellationToken ct) => repo.GetAllWithCountsAsync(ct);

    public async Task<DepartmentDto> CreateAsync(SaveDepartmentDto dto, CancellationToken ct)
    {
        var name = dto.Name.Trim();
        if (await repo.NameExistsAsync(name, null, ct))
            throw new ConflictException($"Department '{name}' already exists.");
        var entity = new Department { Name = name, Description = dto.Description?.Trim() };
        repo.Add(entity);
        await repo.SaveChangesAsync(ct);
        return new DepartmentDto(entity.Id, entity.Name, entity.Description, 0);
    }

    public async Task UpdateAsync(int id, SaveDepartmentDto dto, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Department {id} was not found.");
        var name = dto.Name.Trim();
        if (await repo.NameExistsAsync(name, id, ct))
            throw new ConflictException($"Department '{name}' already exists.");
        entity.Name = name;
        entity.Description = dto.Description?.Trim();
        await repo.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await repo.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Department {id} was not found.");
        if (await repo.HasActiveEmployeesAsync(id, ct))
            throw new ConflictException("Cannot delete a department that still has employees. Move them first.");
        repo.Remove(entity);
        await repo.SaveChangesAsync(ct);
    }
}

public class SaveDepartmentValidator : AbstractValidator<SaveDepartmentDto>
{
    public SaveDepartmentValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
