using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class HouseRule : IEntity
{
    [Required]
    public string Name { get; set; } = null!;
    public Guid Identifier { get; set; }
}