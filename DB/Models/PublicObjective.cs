using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class PublicObjective : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Points { get; set; }

    /// <summary>
    /// The expansion that the objective comes with. Objectives from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }
    public virtual Expansion? Expansion { get; set; }
}
