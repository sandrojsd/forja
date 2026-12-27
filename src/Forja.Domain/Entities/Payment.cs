using Forja.Domain.Common;
using Forja.Domain.Enums;

namespace Forja.Domain.Entities;

public class Payment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CompetenceYear { get; set; }
    public int CompetenceMonth { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pendente;
    public string? Notes { get; set; }
}
