namespace Forja.Application.Common;

public static class StrengthHelper
{
    /// <summary>Estimativa de 1RM pela fórmula de Epley: weight × (1 + reps/30).</summary>
    public static decimal EstimateOneRepMax(decimal weightKg, int reps)
    {
        if (weightKg <= 0 || reps <= 0)
        {
            return 0m;
        }

        return decimal.Round(weightKg * (1m + reps / 30m), 2, MidpointRounding.AwayFromZero);
    }
}
