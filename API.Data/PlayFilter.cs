namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Chooses the games to list or include in statistics. Games have to match everything that is set.
/// </summary>
public class PlayFilter
{
    /// <summary>
    /// Whether the game is finished, in progress or abandoned, or any of those if null
    /// </summary>
    public PlayStatus? Status { get; set; }

    /// <summary>
    /// The game had one of these numbers of players, or any number if empty
    /// </summary>
    public int[] PlayerCounts { get; set; } = [];

    /// <summary>
    /// All of these people played in the game, possibly along with others.
    /// </summary>
    public Guid[] WithPeople { get; set; } = [];

    /// <summary>
    /// None of these people played in the game
    /// </summary>
    public Guid[] WithoutPeople { get; set; } = [];

    /// <summary>
    /// All of these factions were played in the game, possibly along with others.
    /// </summary>
    public Guid[] WithFactions { get; set; } = [];

    /// <summary>
    /// None of these factions were played in the game
    /// </summary>
    public Guid[] WithoutFactions { get; set; } = [];

    /// <summary>
    /// The game used all of these expansions
    /// </summary>
    public Guid[] WithExpansions { get; set; } = [];

    /// <summary>
    /// The game did not use any of these expansions
    /// </summary>
    public Guid[] WithoutExpansions { get; set; } = [];
}
