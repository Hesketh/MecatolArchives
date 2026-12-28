using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Map : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int PlayerCount { get; set; }

    /// <summary>
    /// The map string
    /// </summary>
    public string Tiles { get; set; } = null!;

    /// <summary>
    /// Anything that admins want to find the map by
    /// </summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// The expansions needed for the tiles of the map, kept so that they need not be worked out each time
    /// </summary>
    public virtual ICollection<Expansion> Expansions { get; set; } = [];
}
