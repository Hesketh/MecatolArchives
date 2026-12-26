namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Two sides of a tile that a hyperlane joins, before the tile is turned. They are numbered clockwise from 0 at the top.
/// </summary>
public sealed record HyperlaneConnection(int From, int To);

/// <summary>
/// Finds what is adjacent on a map, including along hyperlanes
/// </summary>
public static class Hyperlanes
{
    public const int Sides = 6;

    // In the order that the sides are numbered
    private static readonly (int Q, int R)[] Edges = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)];

    /// <summary>
    /// What the hyperlanes of the game join. This is what their tiles start with, and is used for those that have not
    /// been added.
    /// </summary>
    /// <remarks>From https://github.com/KeeganW/ti4, which https://github.com/shenanigans-be/miltydraft agrees with</remarks>
    private static readonly Dictionary<string, HyperlaneConnection[]> Official = new()
    {
        ["83A"] = [new(1, 4)],
        ["83B"] = [new(0, 2), new(0, 3), new(3, 5)],
        ["84A"] = [new(2, 5)],
        ["84B"] = [new(0, 3), new(0, 4), new(1, 3)],
        ["85A"] = [new(1, 5)],
        ["85B"] = [new(0, 2), new(0, 3), new(3, 5)],
        ["86A"] = [new(1, 5)],
        ["86B"] = [new(0, 3), new(0, 4), new(1, 3)],
        ["87A"] = [new(0, 2), new(2, 4), new(2, 5)],
        ["87B"] = [new(0, 2), new(0, 3)],
        ["88A"] = [new(0, 4), new(1, 4), new(2, 4)],
        ["88B"] = [new(0, 2), new(0, 3), new(3, 5)],
        ["89A"] = [new(0, 2), new(0, 4), new(2, 4)],
        ["89B"] = [new(0, 3), new(0, 4)],
        ["90A"] = [new(1, 5), new(2, 4)],
        ["90B"] = [new(0, 3), new(0, 4)],
        ["91A"] = [new(0, 3), new(0, 4), new(1, 3)],
        ["91B"] = [new(0, 2), new(0, 3)]
    };

    /// <returns>What a hyperlane of the game joins, which is nothing for any other tile</returns>
    public static IReadOnlyList<HyperlaneConnection> OfficialConnections(string number)
    {
        return Official.GetValueOrDefault(number) ?? [];
    }

    /// <returns>Whether a tile is a hyperlane from its number alone, which not all homebrew ones can be known by</returns>
    public static bool IsHyperlaneNumber(string number)
    {
        return Official.ContainsKey(number) || number.StartsWith("HYP", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsHyperlane(string number, TileDetails? details)
    {
        return IsHyperlaneNumber(number) || details?.Hyperlanes.Count > 0;
    }

    /// <returns>Each pair of sides once, with the lower first</returns>
    public static List<HyperlaneConnection> Tidy(IEnumerable<HyperlaneConnection> connections)
    {
        return connections.Select(x => new HyperlaneConnection(Math.Min(x.From, x.To), Math.Max(x.From, x.To)))
            .Distinct().OrderBy(x => x.From).ThenBy(x => x.To).ToList();
    }

    /// <summary>
    /// The places with systems that are adjacent to another. Wormholes are not included.
    /// </summary>
    /// <param name="at">The tile in a place, or null if there is none</param>
    /// <param name="tiles">What is recorded for each tile, by number</param>
    public static HashSet<(int Q, int R)> Adjacent((int Q, int R) place, Func<(int Q, int R), MapTile?> at,
        IReadOnlyDictionary<string, TileDetails> tiles)
    {
        var found = new HashSet<(int Q, int R)>();
        // Hyperlanes can lead back to where they were entered
        var followed = new HashSet<((int, int), int)>();
        for (var side = 0; side < Sides; side++)
            Follow(place, side);

        found.Remove(place);
        return found;

        void Follow((int Q, int R) from, int side)
        {
            var next = (Q: from.Q + Edges[side].Q, R: from.R + Edges[side].R);
            if (at(next) is not { } tile) return;

            var details = tile.Number == null ? null : tiles.GetValueOrDefault(tile.Number);
            if (tile.Number == null || !IsHyperlane(tile.Number, details))
            {
                found.Add(next);
                return;
            }

            var entry = (side + 3) % Sides;
            if (!followed.Add((next, entry))) return;

            var connections = details == null ? OfficialConnections(tile.Number) : details.Hyperlanes.AsEnumerable();
            foreach (var (a, b) in connections)
            {
                var (start, end) = ((a + tile.Rotation) % Sides, (b + tile.Rotation) % Sides);
                if (start == entry) Follow(next, end);
                else if (end == entry) Follow(next, start);
            }
        }
    }
}
