using Forja.Application.Abstractions;
using Forja.Domain.Common;
using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Forja.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ITenantContext _tenantContext;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<TenantExerciseOverride> TenantExerciseOverrides => Set<TenantExerciseOverride>();
    public DbSet<WorkoutPlan> WorkoutPlans => Set<WorkoutPlan>();
    public DbSet<WorkoutDay> WorkoutDays => Set<WorkoutDay>();
    public DbSet<WorkoutExercise> WorkoutExercises => Set<WorkoutExercise>();
    public DbSet<WorkoutSetLog> WorkoutSetLogs => Set<WorkoutSetLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.Entity<User>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<Student>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<Payment>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        // Global catalog (TenantId null) + custom exercises of the current tenant.
        modelBuilder.Entity<Exercise>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue
            || e.TenantId == null
            || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<TenantExerciseOverride>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<WorkoutPlan>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<WorkoutDay>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<WorkoutExercise>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<WorkoutSetLog>().HasQueryFilter(e =>
            !_tenantContext.TenantId.HasValue || e.TenantId == _tenantContext.TenantId);

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ITenantScoped>())
        {
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty && _tenantContext.TenantId.HasValue)
            {
                entry.Entity.TenantId = _tenantContext.TenantId.Value;
            }
        }

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
