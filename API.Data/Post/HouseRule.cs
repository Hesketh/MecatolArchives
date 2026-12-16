using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class HouseRule
{
    [Required]
    public string Name { get; set; } = null!;
}