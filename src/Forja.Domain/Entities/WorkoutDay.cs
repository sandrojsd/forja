using Forja.Domain.Common;

namespace Forja.Domain.Entities;

public class WorkoutDay : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid WorkoutPlanId { get; set; }
    public WorkoutPlan WorkoutPlan { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public DayOfWeek? DayOfWeek { get; set; }

    public ICollection<WorkoutExercise> Exercises { get; set; } = new List<WorkoutExercise>();
}
