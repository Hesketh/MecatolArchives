namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Two adjacent tiles that would be kept apart if there was another way
/// </summary>
/// <param name="Anomalies">Whether both are anomalies</param>
/// <param name="Wormholes">The kinds of wormhole that both have</param>
public sealed record MapClash(string First, string Second, bool Anomalies, Wormholes Wormholes)
{
    /// <param name="tiles">What is recorded for each tile. Those with nothing recorded are left out.</param>
    public static IReadOnlyList<MapClash> Find(IReadOnlyList<MapTile> map, IReadOnlyDictionary<string, TileDetails> tiles)
    {
        var places = map.ToDictionary(x => (x.Q, x.R));
        var order = map.Select((x, i) => ((x.Q, x.R), i)).ToDictionary(x => x.Item1, x => x.i);

        var clashes = new List<MapClash>();
        foreach (var tile in map)
        {
            if (Recorded(tile) is not { } first) continue;

            var place = (tile.Q, tile.R);
            // Each pair is only looked at from the tile that comes first
            foreach (var other in Hyperlanes.Adjacent(place, x => places.GetValueOrDefault(x), tiles)
                         .Where(x => order[x] > order[place]).OrderBy(x => order[x]).Select(x => places[x]))
            {
                if (Recorded(other) is not { } second) continue;

                var anomalies = first.Anomalies != Data.Anomalies.None && second.Anomalies != Data.Anomalies.None;
                var wormholes = first.Wormholes & second.Wormholes;
                if (anomalies || wormholes != Data.Wormholes.None)
                    clashes.Add(new MapClash(tile.Number!, other.Number!, anomalies, wormholes));
            }
        }

        return clashes;

        TileDetails? Recorded(MapTile tile)
        {
            var details = tile.Number == null ? null : tiles.GetValueOrDefault(tile.Number);
            return details == null || Hyperlanes.IsHyperlane(tile.Number!, details) ? null : details;
        }
    }
}
