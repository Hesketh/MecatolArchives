namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// Points that an agenda gives, or takes if they are negative
/// </summary>
public class AgendaPoints
{
    public Guid AgendaIdentifier { get; set; }

    /// <summary>
    /// The number of an AgendaMoment
    /// </summary>
    public int Moment { get; set; }

    /// <summary>
    /// The number of an AgendaTarget
    /// </summary>
    public int Target { get; set; }

    public int Points { get; set; }
}
