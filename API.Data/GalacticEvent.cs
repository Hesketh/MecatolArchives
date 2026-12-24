using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class GalacticEvent : IEntity
{
    [Required]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The expansion that the event comes with
    /// </summary>
    public Guid ExpansionIdentifier { get; set; }

    public Guid Identifier { get; set; }
}
