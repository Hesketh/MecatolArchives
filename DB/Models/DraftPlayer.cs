namespace Hesketh.MecatolArchives.DB.Models;

public class DraftPlayer
{
    public Guid DraftIdentifier { get; set; }

    /// <summary>
    /// When they pick in the first round, from 1
    /// </summary>
    public int Order { get; set; }

    public Guid PersonIdentifier { get; set; }
    public virtual Person Person { get; set; } = null!;
}
