using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forja.Infrastructure.Persistence.Configurations;

public class WorkoutSetLogConfiguration : IEntityTypeConfiguration<WorkoutSetLog>
{
    public void Configure(EntityTypeBuilder<WorkoutSetLog> builder)
    {
        builder.ToTable("workout_set_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.WeightKg).HasPrecision(8, 2);
        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.PerformedAt });
        builder.HasIndex(x => new { x.StudentId, x.ExerciseId, x.PerformedAt });
        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Student)
            .WithMany(s => s.SetLogs)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Exercise)
            .WithMany()
            .HasForeignKey(x => x.ExerciseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.WorkoutExercise)
            .WithMany()
            .HasForeignKey(x => x.WorkoutExerciseId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
