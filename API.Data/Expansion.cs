using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Expansion : IEntity
{
    [Required]
    public string Name { get; set; } = null!;
    public Guid Identifier { get; set; }
}