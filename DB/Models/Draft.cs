using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Draft : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;
    public DateTime UtcCreated { get; set; }

    /// <remarks>As named by the API</remarks>
    public int Kind { get; set; }

    /// <summary>
    /// A copy of the map string of a premade map, so that changes to the saved map do not affect the draft
    /// </summary>
    public string? Map { get; set; }

    /// <summary>
    /// The tile numbers of each slice, separated by spaces, with the slices separated by semicolons
    /// </summary>
    public string? Slices { get; set; }

    /// <summary>
    /// Goes up with every change, so that two at the same time cannot both be made
    /// </summary>
    public int Revision { get; set; }

    public virtual ICollection<DraftPlayer> Players { get; set; } = [];
    public virtual ICollection<DraftPick> Picks { get; set; } = [];
    public virtual ICollection<Faction> Factions { get; set; } = [];
    public virtual ICollection<Expansion> Expansions { get; set; } = [];

    /// <summary>
    /// The game that was made from the draft
    /// </summary>
    public Guid? PlayIdentifier { get; set; }
    public virtual Play? Play { get; set; }
}
