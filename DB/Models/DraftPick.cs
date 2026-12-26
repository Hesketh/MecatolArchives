namespace Hesketh.MecatolArchives.DB.Models;

/// <remarks>Who made it follows from the number</remarks>
public class DraftPick
{
    public Guid DraftIdentifier { get; set; }

    /// <summary>
    /// The first pick of the draft is 1
    /// </summary>
    public int Number { get; set; }

    /// <remarks>As named by the API</remarks>
    public int Category { get; set; }

    /// <summary>
    /// The slice, position or place in the speaker order, from 1. Zero for a faction.
    /// </summary>
    public int Value { get; set; }

    public Guid? FactionIdentifier { get; set; }
}
