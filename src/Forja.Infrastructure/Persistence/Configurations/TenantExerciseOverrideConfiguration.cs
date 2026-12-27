using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forja.Infrastructure.Persistence.Configurations;

public class TenantExerciseOverrideConfiguration : IEntityTypeConfiguration<TenantExerciseOverride>
{
    public void Configure(EntityTypeBuilder<TenantExerciseOverride> builder)
    {
        builder.ToTable("tenant_exercise_overrides");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.VideoUrl).HasMaxLength(500);
        builder.Property(x => x.ThumbnailUrl).HasMaxLength(500);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.TenantId, x.ExerciseId }).IsUnique();
        builder.HasOne(x => x.Tenant)
            .WithMany(t => t.ExerciseOverrides)
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Exercise)
            .WithMany()
            .HasForeignKey(x => x.ExerciseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
