namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// Points that a player gained from an agenda, or lost if they are negative
/// </summary>
public class CompanionAward
{
    public Guid PlayIdentifier { get; set; }

    /// <summary>
    /// The number of the event that it is part of
    /// </summary>
    public int Number { get; set; }

    /// <remarks>Always one of the seats, which are kept for as long as the game is</remarks>
    public Guid PersonIdentifier { get; set; }

    public int Points { get; set; }
}
