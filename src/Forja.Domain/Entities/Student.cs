using Forja.Domain.Common;

namespace Forja.Domain.Entities;

public class Student : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string WhatsApp { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public string? Goal { get; set; }
    public string? HealthNotes { get; set; }
    public string PlanName { get; set; } = "Mensal";
    public decimal MonthlyFee { get; set; }
    public int PaymentDueDay { get; set; } = 5;
    public bool IsActive { get; set; } = true;

    public User? User { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
    public ICollection<WorkoutSetLog> SetLogs { get; set; } = new List<WorkoutSetLog>();
}
