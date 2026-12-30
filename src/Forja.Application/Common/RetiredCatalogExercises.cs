namespace Forja.Application.Common;

/// <summary>
/// Exercícios globais retirados do catálogo built-in.
/// Permanecem no banco apenas quando treinos ou histórico ainda os referenciam.
/// </summary>
public static class RetiredCatalogExercises
{
    public static readonly IReadOnlySet<string> Slugs = new HashSet<string>(StringComparer.Ordinal)
    {
        "rosca-de-punho",
        "elevacao-de-panturrilha-unilateral"
    };

    public static readonly IReadOnlyList<string> Names =
    [
        "Rosca de punho",
        "Elevação de panturrilha unilateral"
    ];

    public static bool IsRetiredGlobal(Guid? tenantId, string name) =>
        tenantId is null && Slugs.Contains(SlugHelper.ToSlug(name));
}
