using EmployeeHub.Domain.Common;

namespace EmployeeHub.Domain.Entities;

public class Department : AuditableEntity
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}

public class Employee : AuditableEntity
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string JobTitle { get; set; } = "";
    public decimal Salary { get; set; }
    public DateTime HireDate { get; set; }

    /// <summary>Soft delete flag. A global query filter hides inactive rows.</summary>
    public bool IsActive { get; set; } = true;

    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    /// <summary>Self-referencing relationship (the classic "employee and manager" SQL question).</summary>
    public int? ManagerId { get; set; }
    public Employee? Manager { get; set; }

    /// <summary>Optimistic concurrency token, regenerated on every update.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public string FullName => $"{FirstName} {LastName}";
}

public class AppUser
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Viewer;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresOn { get; set; }
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string HR = "HR";
    public const string Viewer = "Viewer";
    public const string AdminOrHR = Admin + "," + HR;
}
