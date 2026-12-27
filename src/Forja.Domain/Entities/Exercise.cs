using Forja.Domain.Common;
using Forja.Domain.Enums;

namespace Forja.Domain.Entities;

/// <summary>
/// Catálogo de exercícios. TenantId == null = catálogo global compartilhado;
/// TenantId != null = exercício customizado do tenant.
/// </summary>
public class Exercise : BaseEntity
{
    public Guid? TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    public string Name { get; set; } = string.Empty;
    public string MuscleGroup { get; set; } = string.Empty;
    public string? SubMuscle { get; set; }
    public BodySide BodySide { get; set; } = BodySide.Front;
    public string? Instructions { get; set; }
    public string? Tips { get; set; }
    public string? DefaultLoadHint { get; set; }
    public string? VideoUrl { get; set; }
    public VideoStatus VideoStatus { get; set; } = VideoStatus.Pending;
    public string? ThumbnailUrl { get; set; }
}
