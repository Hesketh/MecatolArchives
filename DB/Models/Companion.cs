namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// What has happened so far in a game that was started from a draft
/// </summary>
public class Companion
{
    public Guid PlayIdentifier { get; set; }
    public virtual Play Play { get; set; } = null!;

    /// <summary>
    /// Knowing this is all that it takes for players to do what they can on their own turn, so it is never given out
    /// along with the game
    /// </summary>
    public Guid Link { get; set; }

    /// <summary>
    /// Knowing this is all that it takes to change anything about the game, so only admins are given it
    /// </summary>
    public Guid ControlLink { get; set; }

    /// <summary>
    /// Whether the page of the draft leads to the companion
    /// </summary>
    public bool ShownOnDraft { get; set; } = true;

    /// <summary>
    /// Goes up with every change, so that two at the same time cannot both be made
    /// </summary>
    public int Revision { get; set; }

    public virtual ICollection<CompanionSeat> Seats { get; set; } = [];
    public virtual ICollection<CompanionEvent> Events { get; set; } = [];
}
