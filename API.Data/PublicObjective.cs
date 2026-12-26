using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class PublicObjective : IEntity
{
    [Required]
    public string Name { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// How many victory points the objective is worth
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "An objective must be worth at least 1 point")]
    public int Points { get; set; } = 1;

    /// <summary>
    /// The expansion that the objective comes with. Objectives from the base game have none.
    /// </summary>
    public Guid? ExpansionIdentifier { get; set; }

    public Guid Identifier { get; set; }
}
