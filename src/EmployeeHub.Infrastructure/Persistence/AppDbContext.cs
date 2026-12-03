using EmployeeHub.Application.Common;
using EmployeeHub.Domain.Common;
using EmployeeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? currentUser = null) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Department>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<Employee>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.JobTitle).HasMaxLength(100).IsRequired();
            // SQLite has no native decimal type; store as REAL so ORDER BY / SUM run in the database.
            // With SQL Server you would use HasPrecision(12, 2) instead.
            e.Property(x => x.Salary).HasConversion<double>();
            e.Property(x => x.Version).IsConcurrencyToken();
            e.Ignore(x => x.FullName);

            // Filtered unique index: email must be unique among *active* employees only,
            // so a soft-deleted employee's email can be reused.
            e.HasIndex(x => x.Email).IsUnique().HasFilter("IsActive = 1");
            e.HasIndex(x => new { x.LastName, x.FirstName });   // supports default sort

            e.HasOne(x => x.Department).WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Manager).WithMany()
                .HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.SetNull);

            // Soft delete: every query automatically excludes inactive employees.
            e.HasQueryFilter(x => x.IsActive);
        });

        b.Entity<AppUser>(e =>
        {
            e.Property(x => x.UserName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Role).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.UserName).IsUnique();
        });
    }

    /// <summary>Fills audit columns in one place instead of in every service.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var user = currentUser?.UserName ?? "system";
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedOn = now;
                entry.Entity.CreatedBy = user;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.ModifiedOn = now;
                entry.Entity.ModifiedBy = user;
            }
        }
        return base.SaveChangesAsync(ct);
    }
}
