namespace Hesketh.MecatolArchives.DB.Models;

/// <remarks>
/// Kept apart from <see cref="Models.Faction"/> so that the images are not loaded whenever a faction is
/// </remarks>
public class FactionIcon
{
    public Guid FactionIdentifier { get; set; }
    public Faction Faction { get; set; } = null!;

    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
}
