using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class Colour
{
    [Required]
    public string Name { get; set; } = null!;
    public string Hex { get; set; } = null!;
}