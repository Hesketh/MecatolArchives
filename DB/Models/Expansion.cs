using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class Expansion : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;

    /// <summary>
    /// Leaves the expansion out of dropdowns, other than where it has already been chosen
    /// </summary>
    public bool Hidden { get; set; } = false;
    
    public virtual ICollection<Play> Plays { get; set; } = null!;
    public virtual ICollection<GalacticEvent> GalacticEvents { get; set; } = null!;
    public virtual ICollection<Agenda> Agendas { get; set; } = null!;
    public virtual ICollection<PublicObjective> PublicObjectives { get; set; } = null!;
    public virtual ICollection<SecretObjective> SecretObjectives { get; set; } = null!;
    public virtual ICollection<Faction> Factions { get; set; } = null!;
    public virtual ICollection<Tile> Tiles { get; set; } = null!;
    public virtual ICollection<Map> Maps { get; set; } = null!;
}