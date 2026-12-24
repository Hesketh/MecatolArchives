namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// The picture of one system tile, as referred to by its number in a map string
/// </summary>
public class Tile
{
    public string Number { get; set; } = null!;

    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;

    /// <summary>
    /// The expansions that the tile comes with. Tiles from the base game have none.
    /// </summary>
    public virtual ICollection<Expansion> Expansions { get; set; } = [];
}
