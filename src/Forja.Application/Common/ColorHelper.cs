using System.Text.RegularExpressions;

namespace Forja.Application.Common;

public static partial class ColorHelper
{
    public const string DefaultAccent = "#E85D04";

    public static bool IsValidHexColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return HexColor().IsMatch(value.Trim());
    }

    public static string NormalizeHexColor(string? value, string fallback = DefaultAccent)
    {
        if (!IsValidHexColor(value))
        {
            return fallback;
        }

        var hex = value!.Trim().ToUpperInvariant();
        return hex.Length == 4
            ? $"#{hex[1]}{hex[1]}{hex[2]}{hex[2]}{hex[3]}{hex[3]}"
            : hex;
    }

    [GeneratedRegex(@"\A#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{3})\z")]
    private static partial Regex HexColor();
}
