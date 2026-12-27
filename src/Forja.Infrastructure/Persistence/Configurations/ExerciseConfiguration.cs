using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forja.Infrastructure.Persistence.Configurations;

public class ExerciseConfiguration : IEntityTypeConfiguration<Exercise>
{
    public void Configure(EntityTypeBuilder<Exercise> builder)
    {
        builder.ToTable("exercises");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.MuscleGroup).HasMaxLength(80).IsRequired();
        builder.Property(x => x.SubMuscle).HasMaxLength(80);
        builder.Property(x => x.Instructions).HasMaxLength(4000);
        builder.Property(x => x.Tips).HasMaxLength(2000);
        builder.Property(x => x.DefaultLoadHint).HasMaxLength(200);
        builder.Property(x => x.VideoUrl).HasMaxLength(500);
        builder.Property(x => x.ThumbnailUrl).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.MuscleGroup, x.Name });
        builder.HasOne(x => x.Tenant)
            .WithMany(t => t.Exercises)
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
