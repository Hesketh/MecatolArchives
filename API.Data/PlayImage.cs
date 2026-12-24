namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The details of a picture from a game, the picture itself is requested separately
/// </summary>
public sealed class PlayImage : IEntity
{
    public DateTime UploadedUtc { get; set; }
    public Guid Identifier { get; set; }
}
