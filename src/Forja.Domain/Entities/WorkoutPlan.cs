using Forja.Domain.Common;

namespace Forja.Domain.Entities;

public class WorkoutPlan : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<WorkoutDay> Days { get; set; } = new List<WorkoutDay>();
}
