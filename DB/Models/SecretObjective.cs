using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hesketh.MecatolArchives.DB.Models;

public class SecretObjective : IEntity, INamed
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Identifier { get; set; }

    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>
    /// The expansion that the objective comes with. Objectives from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }
    public virtual Expansion? Expansion { get; set; }

    /// <summary>
    /// The number of an ObjectivePhase
    /// </summary>
    public int Phase { get; set; }

    /// <summary>
    /// The later version of the objective, if there is one
    /// </summary>
    public Guid? SucceededByIdentifier { get; set; }
    public virtual SecretObjective? SucceededBy { get; set; }
}
