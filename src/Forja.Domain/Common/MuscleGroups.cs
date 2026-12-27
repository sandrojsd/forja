namespace Forja.Domain.Common;

public static class MuscleGroups
{
    public static readonly string[] All =
    [
        "Ombros",
        "Peito",
        "Bíceps",
        "Antebraços",
        "Abdômen",
        "Quadríceps",
        "Panturrilhas",
        "Costas",
        "Tríceps",
        "Glúteos",
        "Posterior de Coxa"
    ];

    public static readonly IReadOnlyDictionary<string, string[]> SubMuscles = new Dictionary<string, string[]>
    {
        ["Ombros"] = ["Deltoide anterior", "Deltoide lateral", "Deltoide posterior"],
        ["Peito"] = ["Peitoral superior", "Peitoral médio", "Peitoral inferior"],
        ["Bíceps"] = ["Cabeça longa", "Cabeça curta"],
        ["Antebraços"] = ["Flexores", "Extensores"],
        ["Abdômen"] = ["Reto abdominal", "Oblíquos", "Transverso"],
        ["Quadríceps"] = ["Reto femoral", "Vasto lateral", "Vasto medial"],
        ["Panturrilhas"] = ["Gastrocnêmio", "Sóleo"],
        ["Costas"] = ["Grande dorsal", "Romboides", "Trapézio médio", "Eretores da espinha"],
        ["Tríceps"] = ["Cabeça longa", "Cabeça lateral", "Cabeça medial"],
        ["Glúteos"] = ["Glúteo máximo", "Glúteo médio"],
        ["Posterior de Coxa"] = ["Bíceps femoral", "Semitendíneo", "Semimembranáceo"]
    };
}
