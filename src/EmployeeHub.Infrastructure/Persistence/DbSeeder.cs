using EmployeeHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Infrastructure.Persistence;

/// <summary>Creates demo users, departments and employees on an empty database.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<AppUser> hasher, CancellationToken ct = default)
    {
        if (!await db.Users.AnyAsync(ct))
        {
            foreach (var (name, role, pwd) in new[]
                     {
                         ("admin", Roles.Admin, "Admin@123"),
                         ("hr", Roles.HR, "Hr@12345"),
                         ("viewer", Roles.Viewer, "Viewer@123")
                     })
            {
                var user = new AppUser { UserName = name, Role = role };
                user.PasswordHash = hasher.HashPassword(user, pwd);
                db.Users.Add(user);
            }
            await db.SaveChangesAsync(ct);
        }

        if (await db.Departments.AnyAsync(ct)) return;

        var depts = new Dictionary<string, Department>
        {
            ["Engineering"] = new() { Name = "Engineering", Description = "Product development and platform" },
            ["Human Resources"] = new() { Name = "Human Resources", Description = "People operations and hiring" },
            ["Finance"] = new() { Name = "Finance", Description = "Accounting, payroll and budgeting" },
            ["Sales"] = new() { Name = "Sales", Description = "Customer acquisition and accounts" },
            ["Quality Assurance"] = new() { Name = "Quality Assurance", Description = "Testing and release quality" }
        };
        db.Departments.AddRange(depts.Values);
        await db.SaveChangesAsync(ct);

        var today = DateTime.UtcNow.Date;
        Employee E(string first, string last, string title, string dept, decimal salary, int daysAgo, Employee? manager = null) => new()
        {
            FirstName = first, LastName = last, Email = $"{first}.{last}@employeehub.dev".ToLowerInvariant(),
            Phone = "+91 98" + ((first + last).Sum(c => c * 7919) % 100000000).ToString("D8"),
            JobTitle = title, Department = depts[dept], Salary = salary, HireDate = today.AddDays(-daysAgo), Manager = manager
        };

        var cto = E("Arjun", "Mehta", "Engineering Manager", "Engineering", 3_200_000, 2400);
        var hrHead = E("Priya", "Sharma", "HR Manager", "Human Resources", 1_900_000, 2100);
        var cfo = E("Rahul", "Verma", "Finance Manager", "Finance", 2_600_000, 2600);
        var salesHead = E("Neha", "Kapoor", "Sales Manager", "Sales", 2_300_000, 1800);
        var qaLead = E("Vikram", "Iyer", "QA Lead", "Quality Assurance", 1_800_000, 1500);
        db.Employees.AddRange(cto, hrHead, cfo, salesHead, qaLead);

        db.Employees.AddRange(
            E("Sneha", "Patil", "Senior Software Engineer", "Engineering", 2_100_000, 1200, cto),
            E("Amit", "Kulkarni", "Software Engineer", "Engineering", 1_200_000, 700, cto),
            E("Kiran", "Reddy", "Software Engineer", "Engineering", 1_150_000, 420, cto),
            E("Pooja", "Nair", "Frontend Developer", "Engineering", 1_050_000, 300, cto),
            E("Rohan", "Joshi", "Backend Developer", "Engineering", 1_100_000, 60, cto),
            E("Ananya", "Gupta", "DevOps Engineer", "Engineering", 1_400_000, 950, cto),
            E("Sanjay", "Pillai", "Software Engineer", "Engineering", 980_000, 25, cto),
            E("Meera", "Desai", "HR Executive", "Human Resources", 650_000, 800, hrHead),
            E("Farhan", "Shaikh", "Talent Acquisition Specialist", "Human Resources", 720_000, 45, hrHead),
            E("Divya", "Menon", "Accountant", "Finance", 850_000, 1100, cfo),
            E("Suresh", "Rao", "Financial Analyst", "Finance", 1_000_000, 500, cfo),
            E("Kavya", "Bhat", "Account Executive", "Sales", 900_000, 650, salesHead),
            E("Aditya", "Singh", "Sales Executive", "Sales", 700_000, 80, salesHead),
            E("Ritu", "Chauhan", "Business Development Executive", "Sales", 760_000, 330, salesHead),
            E("Manish", "Pandey", "QA Engineer", "Quality Assurance", 900_000, 600, qaLead),
            E("Swati", "Jain", "Automation Test Engineer", "Quality Assurance", 1_050_000, 210, qaLead),
            E("Nikhil", "Saxena", "QA Engineer", "Quality Assurance", 820_000, 15, qaLead));

        await db.SaveChangesAsync(ct);
    }
}
