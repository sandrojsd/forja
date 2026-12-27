using Forja.Domain.Common;
using Forja.Domain.Enums;

namespace Forja.Domain.Entities;

/// <summary>
/// Sobrescrita por tenant de mídia/status de um exercício do catálogo global
/// (ou metadados de vídeo de um exercício customizado, quando aplicável).
/// Impede que um tenant mute o catálogo global compartilhado.
/// </summary>
public class TenantExerciseOverride : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    public string? VideoUrl { get; set; }
    public VideoStatus VideoStatus { get; set; } = VideoStatus.Pending;
    public string? ThumbnailUrl { get; set; }
    public string? Notes { get; set; }
}
