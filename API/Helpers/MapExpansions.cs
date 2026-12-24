using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.EntityFrameworkCore;
using Map = Hesketh.MecatolArchives.DB.Models.Map;

namespace Hesketh.MecatolArchives.API.Helpers;

/// <summary>
/// Works out the expansions that are needed for the tiles of maps
/// </summary>
public static class MapExpansions
{
    /// <summary>
    /// Sets the expansions of each map from its tiles, without saving
    /// </summary>
    public static async Task UpdateAsync(MecatolArchivesDbContext db, ICollection<Map> maps)
    {
        var numbers = maps.SelectMany(x => Numbers(x.Tiles)).Distinct().ToList();
        var tiles = await db.Tiles
            .Where(x => numbers.Contains(x.Number) && x.Expansions.Any())
            .Select(x => new { x.Number, Expansions = x.Expansions.Select(y => y.Identifier).ToList() })
            .ToDictionaryAsync(x => x.Number, x => x.Expansions);
        var expansions = await db.Expansions.OrderBy(x => x.Name).ToListAsync();

        foreach (var map in maps)
        {
            var choices = Numbers(map.Tiles).Where(tiles.ContainsKey).Select(x => tiles[x]).ToList();

            // Tiles that only come with one expansion need it. A tile that comes with several needs any one of them,
            // for which whichever covers the most of the remaining tiles is taken.
            var required = choices.Where(x => x.Count == 1).Select(x => x[0]).ToHashSet();
            var remaining = choices.Where(x => !x.Any(required.Contains)).ToList();
            while (remaining.Count > 0)
            {
                var next = expansions
                    .OrderByDescending(x => remaining.Count(y => y.Contains(x.Identifier)))
                    .First().Identifier;
                required.Add(next);
                remaining.RemoveAll(x => x.Contains(next));
            }

            var wanted = expansions.Where(x => required.Contains(x.Identifier)).ToList();
            map.Expansions.Clear();
            foreach (var expansion in wanted)
                map.Expansions.Add(expansion);
        }
    }

    /// <summary>
    /// Updates the expansions of every map, after a change to those of a tile
    /// </summary>
    public static async Task RefreshAsync(MecatolArchivesDbContext db)
    {
        await UpdateAsync(db, await db.Maps.ToListAsync());
        await db.SaveChangesAsync();
    }

    private static IEnumerable<string> Numbers(string tiles)
    {
        return (MapString.Parse(tiles) ?? []).Select(x => x.Number).OfType<string>();
    }
}
