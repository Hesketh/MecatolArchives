namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class FinishPlay
{
    /// <summary>
    /// The people that won, which can be more than one as there are variants with teams
    /// </summary>
    public ICollection<Guid> WinnerIdentifiers { get; set; } = new HashSet<Guid>();
}
