namespace EmployeeHub.Application.Common;

/// <summary>Business-rule exceptions. The API's global exception handler maps each one
/// to the right HTTP status code (404, 409, 401) so controllers stay clean.</summary>
public class NotFoundException(string message) : Exception(message);
public class ConflictException(string message) : Exception(message);
public class UnauthorizedException(string message) : Exception(message);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public record EmployeeQuery
{
    public string? Search { get; init; }
    public int? DepartmentId { get; init; }
    public string SortBy { get; init; } = "name";
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>Abstraction over HttpContext.User so lower layers don't depend on ASP.NET Core.</summary>
public interface ICurrentUser
{
    string? UserName { get; }
}
