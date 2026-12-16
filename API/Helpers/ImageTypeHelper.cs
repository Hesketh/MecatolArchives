namespace Hesketh.MecatolArchives.API.Helpers;

public static class ImageTypeHelper
{
    /// <summary>
    /// Works out the type from the image itself, as the name and type sent with an upload can be wrong.
    /// SVG is left out because it can contain scripts.
    /// </summary>
    /// <returns>Null if it is not a supported image</returns>
    public static string? GetContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return "image/png";
        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WEBP"u8))
            return "image/webp";
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return "image/jpeg";
        return null;
    }
}
