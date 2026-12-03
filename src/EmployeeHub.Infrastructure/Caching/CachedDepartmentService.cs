using EmployeeHub.Application.Departments;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeHub.Infrastructure.Caching;

/// <summary>Decorator pattern: wraps the real DepartmentService and adds caching
/// without changing it. Reads are cached; every write invalidates the cache.</summary>
public class CachedDepartmentService(DepartmentService inner, IMemoryCache cache) : IDepartmentService
{
    private const string Key = "departments:all";

    public async Task<List<DepartmentDto>> GetAllAsync(CancellationToken ct) =>
        (await cache.GetOrCreateAsync(Key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return inner.GetAllAsync(ct);
        }))!;

    public async Task<DepartmentDto> CreateAsync(SaveDepartmentDto dto, CancellationToken ct)
    {
        var result = await inner.CreateAsync(dto, ct);
        cache.Remove(Key);
        return result;
    }

    public async Task UpdateAsync(int id, SaveDepartmentDto dto, CancellationToken ct)
    {
        await inner.UpdateAsync(id, dto, ct);
        cache.Remove(Key);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        await inner.DeleteAsync(id, ct);
        cache.Remove(Key);
    }

    /// <summary>Employee changes alter the per-department counts, so they invalidate too.</summary>
    public static void Invalidate(IMemoryCache cache) => cache.Remove(Key);
}
