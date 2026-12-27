using Forja.Domain.Common;
using Forja.Domain.Enums;

namespace Forja.Domain.Entities;

public class WorkoutSetLog : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    public Guid? WorkoutExerciseId { get; set; }
    public WorkoutExercise? WorkoutExercise { get; set; }

    public int Reps { get; set; }
    public decimal WeightKg { get; set; }
    public SetDifficulty Difficulty { get; set; } = SetDifficulty.Moderado;
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
}
