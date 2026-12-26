using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Helpers;

/// <summary>
/// Reads what is known about tiles without their images, which are large
/// </summary>
public static class TileQueries
{
    /// <returns>The expansions of each tile that is not from the base game, by tile number</returns>
    public static async Task<Dictionary<string, ICollection<Guid>>> GetTileExpansionsAsync(
        this MecatolArchivesDbContext db)
    {
        var tiles = await db.Tiles
            .Where(x => x.Expansions.Any())
            .Select(x => new { x.Number, Expansions = x.Expansions.Select(y => y.Identifier).ToList() })
            .ToListAsync();

        return tiles.ToDictionary(x => x.Number, x => (ICollection<Guid>)x.Expansions);
    }

    /// <returns>What is on each tile that it has been recorded for, by tile number</returns>
    public static async Task<Dictionary<string, TileDetails>> GetTileDetailsAsync(this MecatolArchivesDbContext db)
    {
        var tiles = await db.Tiles
            .Where(x => x.HasDetails)
            .Select(x => new { x.Number, x.HomeSystem, x.Anomalies, x.Wormholes, x.Hyperlanes, Planets = x.Planets.ToList() })
            .ToListAsync();

        return tiles.ToDictionary(x => x.Number, x => new TileDetails
        {
            HomeSystem = x.HomeSystem,
            Anomalies = (Anomalies)x.Anomalies,
            Wormholes = (Wormholes)x.Wormholes,
            Planets = x.Planets.OrderBy(y => y.Position).Select(y => new Planet
            {
                Name = y.Name,
                Resources = y.Resources,
                Influence = y.Influence,
                Traits = (PlanetTraits)y.Traits,
                TechSpecialties = (TechSpecialties)y.TechSpecialties,
                Legendary = y.Legendary,
                SpaceStation = y.SpaceStation
            }).ToList(),
            Hyperlanes = ReadHyperlanes(x.Hyperlanes)
        });
    }

    /// <returns>The form that connections are kept in</returns>
    public static string WriteHyperlanes(IEnumerable<HyperlaneConnection> connections)
    {
        return string.Join(',', Hyperlanes.Tidy(connections).Select(x => $"{x.From}-{x.To}"));
    }

    private static List<HyperlaneConnection> ReadHyperlanes(string connections)
    {
        return connections.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => new HyperlaneConnection(x[0] - '0', x[2] - '0'))
            .ToList();
    }
}
