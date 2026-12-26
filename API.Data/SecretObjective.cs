using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class SecretObjective : IEntity
{
    [Required]
    public string Name { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// The expansion that the objective comes with. Objectives from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }

    /// <summary>
    /// When the objective can be scored
    /// </summary>
    [EnumDataType(typeof(ObjectivePhase), ErrorMessage = "The phase must be Status, Action or Agenda")]
    public ObjectivePhase Phase { get; set; }

    /// <summary>
    /// The later version of the objective, which replaces it in games that have the expansion of that version
    /// </summary>
    public Guid? SucceededByIdentifier { get; set; }

    public Guid Identifier { get; set; }
}
