namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// The picture of the reference card of a faction, which Thunder's Edge added for every faction
/// </summary>
/// <remarks>
/// Kept apart from <see cref="Models.Faction"/> so that the images are not loaded whenever a faction is
/// </remarks>
public class FactionReferenceCard
{
    public Guid FactionIdentifier { get; set; }
    public Faction Faction { get; set; } = null!;

    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
}
