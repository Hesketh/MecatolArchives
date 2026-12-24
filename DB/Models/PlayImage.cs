namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// A picture from a game, which only admins may see
/// </summary>
public class PlayImage
{
    public Guid Identifier { get; set; }
    public Guid PlayIdentifier { get; set; }
    public Play Play { get; set; } = null!;

    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow;
    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
}
