using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forja.Infrastructure.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.BrandName).HasMaxLength(200).IsRequired().HasDefaultValue("");
        builder.Property(x => x.AccentColor).HasMaxLength(20).IsRequired();
        builder.Property(x => x.LogoUrl).HasMaxLength(500);
        builder.Property(x => x.WhatsAppNumber).HasMaxLength(30);
        builder.Property(x => x.DefaultMonthlyFee).HasPrecision(10, 2);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired().HasDefaultValue("America/Sao_Paulo");
        builder.Ignore(x => x.EffectiveBrandName);
    }
}
