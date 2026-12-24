using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

public sealed class Faction : IEntity
{
    /// <summary>
    /// The built-in faction for when it is not known what somebody played as
    /// </summary>
    public static readonly Guid UnknownIdentifier = Guid.Parse("609382d1-c969-4144-916a-ad4c13df1352");

    [Required]
    public string Name { get; set; } = null!;
    public bool HideFromStatistics { get; set; } = false;
    public string? Link { get; set; } = null;

    /// <summary>
    /// The number of the tile with the home system on it
    /// </summary>
    public string? HomeTile { get; set; } = null;
    public Guid Identifier { get; set; }
}