namespace Hesketh.MecatolArchives.API.Helpers;

public static class AudioTypeHelper
{
    /// <summary>
    /// Works out the type from the audio itself, as the name and type sent with an upload can be wrong
    /// </summary>
    /// <returns>Null if it is not supported audio</returns>
    public static string? GetContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WAVE"u8))
            return "audio/wav";
        if (content.StartsWith("OggS"u8))
            return "audio/ogg";
        if (content.Length >= 12 && content[4..].StartsWith("ftypM4A "u8))
            return "audio/mp4";
        // An MP3 starts with either its tags or the header of its first frame, which says that it is layer 3
        if (content.StartsWith("ID3"u8) || content.Length >= 2 && content[0] == 0xFF && (content[1] & 0xE6) == 0xE2)
            return "audio/mpeg";
        return null;
    }
}
