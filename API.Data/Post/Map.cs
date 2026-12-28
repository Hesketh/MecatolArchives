using System.ComponentModel.DataAnnotations;

namespace Hesketh.MecatolArchives.API.Data.Post;

public sealed class Map
{
    [Required]
    [StringLength(Data.Map.MaxNameLength, ErrorMessage = "The name must be no longer than 100 characters")]
    public string Name { get; set; } = null!;

    [StringLength(Data.Map.MaxDescriptionLength, ErrorMessage = "The description must be no longer than 2000 characters")]
    public string? Description { get; set; }

    [Range(MapLayout.MinPlayers, MapLayout.MaxPlayers)]
    public int PlayerCount { get; set; }

    [Required]
    [StringLength(Data.Map.MaxTilesLength)]
    public string Tiles { get; set; } = null!;

    [MaxLength(MapTags.MaxCount, ErrorMessage = "There must be no more than 20 tags")]
    public ICollection<string> Tags { get; set; } = [];
}
