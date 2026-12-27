using Forja.Domain.Common;

namespace Forja.Domain.Entities;

public class WorkoutExercise : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid WorkoutDayId { get; set; }
    public WorkoutDay WorkoutDay { get; set; } = null!;

    public Guid ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    public int Order { get; set; }
    public int Sets { get; set; } = 3;
    public string Reps { get; set; } = "12";
    public string? LoadHint { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
}
