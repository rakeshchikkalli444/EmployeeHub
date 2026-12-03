namespace EmployeeHub.Domain.Common;

/// <summary>Base class for entities that track who created/changed them and when.
/// Audit values are filled automatically in AppDbContext.SaveChangesAsync.</summary>
public abstract class AuditableEntity
{
    public int Id { get; set; }
    public DateTime CreatedOn { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public string? ModifiedBy { get; set; }
}
