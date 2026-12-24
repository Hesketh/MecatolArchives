using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class GalacticEvent
{
    [Required]
    public string Name { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// The expansions that the event comes with, of which there is at least one
    /// </summary>
    public ICollection<Guid> ExpansionIdentifiers { get; set; } = [];
}
