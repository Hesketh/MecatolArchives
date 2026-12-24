using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Faction : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;
    public string? Link { get; set; } = null;
    public bool HideFromStatistics { get; set; } = false;

    /// <summary>
    /// The number of the tile with the home system on it
    /// </summary>
    public string? HomeTile { get; set; } = null;

    /// <summary>
    /// The expansions that add the faction, having any one of which is enough to play it.
    /// Factions from the base game have none.
    /// </summary>
    public virtual ICollection<Expansion> Expansions { get; set; } = [];
}