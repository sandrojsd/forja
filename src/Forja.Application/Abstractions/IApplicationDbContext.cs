using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<User> Users { get; }
    DbSet<Student> Students { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Exercise> Exercises { get; }
    DbSet<TenantExerciseOverride> TenantExerciseOverrides { get; }
    DbSet<WorkoutPlan> WorkoutPlans { get; }
    DbSet<WorkoutDay> WorkoutDays { get; }
    DbSet<WorkoutExercise> WorkoutExercises { get; }
    DbSet<WorkoutSetLog> WorkoutSetLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
