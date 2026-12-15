using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Faction : IEntity
{
    [Required]
    public string Name { get; set; } = null!;
    public bool HideFromStatistics { get; set; } = false;
    public string? Link { get; set; } = null;
    public Guid Identifier { get; set; }
}