using System.Buffers.Binary;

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

    /// <returns>Null if it is not a PNG or WebP image whose size can be read</returns>
    public static (int Width, int Height)? GetSize(ReadOnlySpan<byte> content)
    {
        var contentType = GetContentType(content);
        if (contentType == "image/png" && content.Length >= 24)
            return (BinaryPrimitives.ReadInt32BigEndian(content[16..]),
                BinaryPrimitives.ReadInt32BigEndian(content[20..]));

        if (contentType != "image/webp" || content.Length < 30) return null;

        // WebP has three layouts, each of which keeps the size differently
        var chunk = content[12..16];
        if (chunk.SequenceEqual("VP8X"u8))
            return (ReadUInt24(content[24..]) + 1, ReadUInt24(content[27..]) + 1);
        if (chunk.SequenceEqual("VP8 "u8))
            return (BinaryPrimitives.ReadUInt16LittleEndian(content[26..]) & 0x3FFF,
                BinaryPrimitives.ReadUInt16LittleEndian(content[28..]) & 0x3FFF);
        if (chunk.SequenceEqual("VP8L"u8))
        {
            var bits = BinaryPrimitives.ReadUInt32LittleEndian(content[21..]);
            return ((int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1);
        }

        return null;
    }

    private static int ReadUInt24(ReadOnlySpan<byte> content)
    {
        return content[0] | (content[1] << 8) | (content[2] << 16);
    }
}
