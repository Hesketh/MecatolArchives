using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class GalacticEvent
{
    [Required]
    public string Name { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    public Guid ExpansionIdentifier { get; set; }
}
