namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// The sound that is played when a strategy card is used
/// </summary>
public class StrategyCardCue
{
    /// <summary>
    /// The initiative of the strategy card, as those are not in the database themselves
    /// </summary>
    public int Card { get; set; }

    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
}
