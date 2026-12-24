namespace Hesketh.MecatolArchives.DB.Models;

/// <summary>
/// A planet, or space station, on a system tile
/// </summary>
public class TilePlanet
{
    public string TileNumber { get; set; } = null!;

    /// <summary>
    /// The order of the planets of a tile
    /// </summary>
    public int Position { get; set; }

    public string Name { get; set; } = null!;
    public int Resources { get; set; }
    public int Influence { get; set; }

    /// <remarks>Flags, as named by the API</remarks>
    public int Traits { get; set; }

    /// <remarks>Flags, as named by the API</remarks>
    public int TechSpecialties { get; set; }

    public bool Legendary { get; set; }
    public bool SpaceStation { get; set; }
}
