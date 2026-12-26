namespace Hesketh.MecatolArchives.DB.Models;

/// <remarks>Copied from the draft, so that it can be deleted</remarks>
public class CompanionSeat
{
    public Guid PlayIdentifier { get; set; }

    /// <summary>
    /// Where they sit, from 1 and going clockwise
    /// </summary>
    public int Seat { get; set; }

    /// <summary>
    /// When they pick a strategy card in the first round, with 1 being the speaker
    /// </summary>
    public int SpeakerOrder { get; set; }

    public Guid PersonIdentifier { get; set; }
    public virtual Person Person { get; set; } = null!;
}
