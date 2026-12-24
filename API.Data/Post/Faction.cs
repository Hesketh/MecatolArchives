using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class Faction
{
    [Required]
    public string Name { get; set; } = null!;
    public bool HideFromStatistics { get; set; } = false;   
    public string? Link { get; set; } = null;

    /// <summary>
    /// The number of the tile with the home system on it
    /// </summary>
    public string? HomeTile { get; set; } = null;

    /// <summary>
    /// The expansions that add the faction, having any one of which is enough to play it.
    /// Factions from the base game have none.
    /// </summary>
    public ICollection<Guid> ExpansionIdentifiers { get; set; } = [];
}