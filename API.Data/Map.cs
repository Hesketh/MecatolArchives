using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// A map that has been designed ahead of a game
/// </summary>
public sealed class Map : IEntity
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 2000;
    public const int MaxTilesLength = 1000;

    [Required]
    [StringLength(MaxNameLength, ErrorMessage = "The name must be no longer than 100 characters")]
    public string Name { get; set; } = null!;

    [StringLength(MaxDescriptionLength, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    [Range(MapLayout.MinPlayers, MapLayout.MaxPlayers)]
    public int PlayerCount { get; set; }

    /// <summary>
    /// The map string, as read by <see cref="MapString"/>
    /// </summary>
    [Required]
    [StringLength(MaxTilesLength)]
    public string Tiles { get; set; } = null!;

    [MaxLength(MapTags.MaxCount, ErrorMessage = "There must be no more than 20 tags")]
    public ICollection<string> Tags { get; set; } = [];

    /// <summary>
    /// The expansions needed for the tiles of the map. Worked out by the API, so ignored when saving.
    /// </summary>
    public ICollection<Guid> ExpansionIdentifiers { get; set; } = [];

    public Guid Identifier { get; set; }
}
