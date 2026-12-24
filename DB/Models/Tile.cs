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
    /// Whether what is on the tile has been recorded, as a tile may have nothing on it
    /// </summary>
    public bool HasDetails { get; set; }

    public bool HomeSystem { get; set; }

    /// <remarks>Flags, as named by the API</remarks>
    public int Anomalies { get; set; }

    /// <remarks>Flags, as named by the API</remarks>
    public int Wormholes { get; set; }

    public virtual ICollection<TilePlanet> Planets { get; set; } = [];

    /// <summary>
    /// The expansions that the tile comes with. Tiles from the base game have none.
    /// </summary>
    public virtual ICollection<Expansion> Expansions { get; set; } = [];
}
