namespace Forja.Application.Common;

public static class ImageSignatureHelper
{
    public const long MaxLogoBytes = 2 * 1024 * 1024;

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    /// <summary>
    /// Valida tamanho, MIME declarado e assinatura (magic bytes) de PNG/JPEG/WebP.
    /// O MIME e a assinatura precisam indicar o mesmo formato.
    /// </summary>
    public static bool TryValidateLogo(
        ReadOnlySpan<byte> content,
        string? contentType,
        out string extension,
        out string error)
    {
        extension = string.Empty;
        error = string.Empty;

        if (content.IsEmpty)
        {
            error = "Arquivo vazio.";
            return false;
        }

        if (content.Length > MaxLogoBytes)
        {
            error = "Logo maior que 2 MB.";
            return false;
        }

        var declared = (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/webp" => ".webp",
            _ => null
        };

        if (declared is null)
        {
            error = "Envie uma imagem PNG, JPEG ou WebP.";
            return false;
        }

        if (Detect(content) != declared)
        {
            error = "Assinatura do arquivo inválida. Envie PNG, JPEG ou WebP válido.";
            return false;
        }

        extension = declared;
        return true;
    }

    private static string? Detect(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(PngSignature))
        {
            return ".png";
        }

        if (content.StartsWith(JpegSignature))
        {
            return ".jpg";
        }

        if (content.Length >= 12
            && content[..4].SequenceEqual("RIFF"u8)
            && content[8..12].SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
