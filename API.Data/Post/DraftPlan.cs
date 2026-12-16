using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class DraftPlan
{
    [Required]
    public string Name { get; set; } = null!;
}