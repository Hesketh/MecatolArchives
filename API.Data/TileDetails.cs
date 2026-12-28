using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// What is on a system tile, for use when drafting
/// </summary>
public sealed class TileDetails
{
    public const int MaxPlanets = 6;
    public const int MaxPlanetNameLength = 64;
    public const int MaxPlanetValue = 20;

    /// <summary>
    /// Whether the tile is the home system of a faction, not which faction
    /// </summary>
    public bool HomeSystem { get; set; }

    public Anomalies Anomalies { get; set; }
    public Wormholes Wormholes { get; set; }
    public ICollection<Planet> Planets { get; set; } = [];

    /// <summary>
    /// The sides that are joined, which makes the tile a hyperlane rather than a system
    /// </summary>
    public ICollection<HyperlaneConnection> Hyperlanes { get; set; } = [];

    /// <param name="details">What is recorded for the tile, if anything</param>
    /// <param name="factionHomes">The tiles that are the home systems of factions</param>
    /// <returns>Whether a tile goes in a home position</returns>
    public static bool IsHome(string number, TileDetails? details, IReadOnlySet<string> factionHomes)
    {
        // The gate to the Creuss home system is put where their home would be
        return number == "17" || factionHomes.Contains(number) || details?.HomeSystem == true;
    }
}

public sealed class Planet
{
    public string Name { get; set; } = string.Empty;
    public int Resources { get; set; }
    public int Influence { get; set; }
    public PlanetTraits Traits { get; set; }
    public TechSpecialties TechSpecialties { get; set; }
    public bool Legendary { get; set; }
    public bool SpaceStation { get; set; }
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<Anomalies>))]
public enum Anomalies
{
    None = 0,
    AsteroidField = 1,
    Nebula = 2,
    Supernova = 4,
    GravityRift = 8,
    EntropicScar = 16
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<Wormholes>))]
public enum Wormholes
{
    None = 0,
    Alpha = 1,
    Beta = 2,
    Gamma = 4,
    Delta = 8,
    Epsilon = 16
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<PlanetTraits>))]
public enum PlanetTraits
{
    None = 0,
    Cultural = 1,
    Hazardous = 2,
    Industrial = 4
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<TechSpecialties>))]
public enum TechSpecialties
{
    None = 0,
    Biotic = 1,
    Warfare = 2,
    Propulsion = 4,
    Cybernetic = 8
}
