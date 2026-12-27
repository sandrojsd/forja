using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forja.Infrastructure.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("students");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.WhatsApp).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Goal).HasMaxLength(500);
        builder.Property(x => x.HealthNotes).HasMaxLength(2000);
        builder.Property(x => x.PlanName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.MonthlyFee).HasPrecision(12, 2);
        builder.HasIndex(x => new { x.TenantId, x.FullName });
        builder.HasOne(x => x.Tenant).WithMany(t => t.Students).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
