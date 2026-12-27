using Forja.Domain.Common;

namespace Forja.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    /// <summary>Nome de exibição da marca (padrão: Name).</summary>
    public string BrandName { get; set; } = string.Empty;

    /// <summary>Cor de destaque da marca (hex #RRGGBB).</summary>
    public string AccentColor { get; set; } = "#E85D04";

    public string? LogoUrl { get; set; }
    public string? WhatsAppNumber { get; set; }
    public decimal? DefaultMonthlyFee { get; set; }
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";
    public bool IsActive { get; set; } = true;

    public string EffectiveBrandName =>
        string.IsNullOrWhiteSpace(BrandName) ? Name : BrandName;

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Exercise> Exercises { get; set; } = new List<Exercise>();
    public ICollection<TenantExerciseOverride> ExerciseOverrides { get; set; } = new List<TenantExerciseOverride>();
    public ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
}
