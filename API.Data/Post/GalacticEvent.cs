using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class GalacticEvent
{
    [Required]
    public string Name { get; set; } = null!;

    public Guid ExpansionIdentifier { get; set; }
}
