using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class Expansion
{
    [Required]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Leaves the expansion out of dropdowns, other than where it has already been chosen
    /// </summary>
    public bool Hidden { get; set; } = false;
}