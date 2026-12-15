namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Chooses the games to include in statistics. Games have to match everything that is set.
/// </summary>
public class PlayFilter
{
    /// <summary>
    /// The game had one of these numbers of players, or any number if empty
    /// </summary>
    public int[] PlayerCounts { get; set; } = [];

    /// <summary>
    /// The game used all of these expansions
    /// </summary>
    public Guid[] WithExpansions { get; set; } = [];

    /// <summary>
    /// The game did not use any of these expansions
    /// </summary>
    public Guid[] WithoutExpansions { get; set; } = [];
}
