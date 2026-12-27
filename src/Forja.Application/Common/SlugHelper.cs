using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Forja.Application.Common;

public static partial class SlugHelper
{
    public static string ToSlug(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "item";
        }

        var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
            else if (char.IsWhiteSpace(ch) || ch is '-' or '_' or '.')
            {
                sb.Append('-');
            }
        }

        var slug = CollapseDashes().Replace(sb.ToString().Normalize(NormalizationForm.FormC), "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "item" : slug;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex CollapseDashes();
}
