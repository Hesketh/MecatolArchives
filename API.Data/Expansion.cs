using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Expansion : IEntity
{
    [Required]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Leaves the expansion out of dropdowns, other than where it has already been chosen
    /// </summary>
    public bool Hidden { get; set; } = false;
    public Guid Identifier { get; set; }
}