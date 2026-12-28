namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Makes random maps that are as even as it can
/// </summary>
public static class MapGenerator
{
    private const int Attempts = 6;
    private const int ChangesPerAttempt = 3000;

    // Mecatol Rex, the gate to the Creuss home system, the Muaat supernova and the Wormhole Nexus all have their own places
    private static readonly HashSet<string> NeverPlaced = ["17", "18", "112", "81", "82", "82A", "82B"];

    /// <returns>Whether a tile is one that can be put anywhere on the map</returns>
    public static bool CanBePlaced(string number, TileDetails? details)
    {
        if (NeverPlaced.Contains(number) || Hyperlanes.IsHyperlane(number, details)) return false;

        return details == null
               || (!details.HomeSystem && details.Planets.All(x => x.Name != "Mecatol Rex"));
    }

    /// <returns>Red backed tiles are anomalies and systems without planets</returns>
    public static bool IsRed(TileDetails details)
    {
        return details.Anomalies != Anomalies.None || details.Planets.Count == 0;
    }

    /// <summary>
    /// Fills the map at random. In order of importance, anomalies are not put next to each other, nor are wormholes
    /// of the same kind, no wormhole is left without another of its kind, and the slices of the players are as even
    /// as can be found.
    /// </summary>
    /// <param name="available">
    /// The tiles that can be used, with what is on each of them. Hyperlanes are not placed, but what those of the layout
    /// join is taken from here.
    /// </param>
    /// <param name="placed">
    /// What is on the tiles that stay where they are, by position, such as home systems in open positions
    /// </param>
    /// <returns>The tile for each open position without one, by position</returns>
    /// <exception cref="InvalidOperationException">There are not enough tiles to fill the map</exception>
    public static Dictionary<int, string> Generate(MapLayout layout, IReadOnlyDictionary<string, TileDetails> available,
        Random random, IReadOnlyDictionary<int, SliceValue>? placed = null)
    {
        placed ??= new Dictionary<int, SliceValue>();
        var usable = available.Where(x => CanBePlaced(x.Key, x.Value))
            .Select(x => new Candidate(x.Key, IsRed(x.Value), SliceValue.Of(x.Value), x.Value))
            // So that the same seed gives the same map
            .OrderBy(x => x.Number, StringComparer.Ordinal)
            .ToList();
        var places = layout.Slots.Count(x => x.Kind == MapSlotKind.Open);
        var open = layout.Slots.Where(x => x.Kind == MapSlotKind.Open && !placed.ContainsKey(x.Index))
            .Select(x => x.Index).ToArray();
        if (open.Length == 0) return [];
        if (usable.Count < open.Length)
            throw new InvalidOperationException(
                $"A map for {layout.PlayerCount} players needs {open.Length} tiles, but only {usable.Count} can be used. " +
                "Choose more expansions, or record what is on more tiles.");

        // When there are too few of one colour, the rest are made up with the other
        var blue = usable.Count(x => !x.Red);
        var red = usable.Count - blue;
        var redWanted = Math.Clamp((int)Math.Round(layout.RedTiles * (double)open.Length / places),
            Math.Max(0, open.Length - blue), Math.Min(red, open.Length));

        var balance = new MapBalance(layout, available);
        var neighbours = layout.Slots
            .Where(x => open.Contains(x.Index))
            .SelectMany(x => layout.Neighbours(x, available)
                .Where(y => open.Contains(y.Index) && y.Index > x.Index)
                .Select(y => (x.Index, y.Index)))
            .ToArray();

        Dictionary<int, Candidate>? best = null;
        var bestScore = default(Score);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var shuffled = usable.ToArray();
            random.Shuffle(shuffled);
            var chosen = shuffled.Where(x => x.Red).Take(redWanted)
                .Concat(shuffled.Where(x => !x.Red).Take(open.Length - redWanted))
                .ToArray();
            random.Shuffle(chosen);
            var spare = shuffled.Except(chosen).ToArray();
            var map = open.Zip(chosen).ToDictionary(x => x.First, x => x.Second);
            var score = Evaluate(map, neighbours, balance, placed);

            for (var change = 0; change < ChangesPerAttempt; change++)
            {
                // Either two tiles of the map change places, or one is exchanged for a spare one of the same colour
                var from = open[random.Next(open.Length)];
                var moved = map[from];
                var other = random.Next(open.Length + spare.Length);
                if (other < open.Length)
                {
                    var to = open[other];
                    (map[from], map[to]) = (map[to], moved);
                    var swapped = Evaluate(map, neighbours, balance, placed);
                    if (swapped.CompareTo(score) <= 0) score = swapped;
                    else (map[from], map[to]) = (moved, map[from]);
                }
                else
                {
                    var index = other - open.Length;
                    if (spare[index].Red != moved.Red) continue;

                    map[from] = spare[index];
                    var exchanged = Evaluate(map, neighbours, balance, placed);
                    if (exchanged.CompareTo(score) <= 0)
                    {
                        score = exchanged;
                        spare[index] = moved;
                    }
                    else map[from] = moved;
                }
            }

            if (best != null && score.CompareTo(bestScore) >= 0) continue;
            (best, bestScore) = (map, score);
        }

        return best!.ToDictionary(x => x.Key, x => x.Value.Number);
    }

    private static Score Evaluate(Dictionary<int, Candidate> map, (int, int)[] neighbours, MapBalance balance,
        IReadOnlyDictionary<int, SliceValue> placed)
    {
        int anomalies = 0, wormholes = 0;
        foreach (var (a, b) in neighbours)
        {
            var (first, second) = (map[a].Details, map[b].Details);
            if (first.Anomalies != Anomalies.None && second.Anomalies != Anomalies.None) anomalies++;
            if ((first.Wormholes & second.Wormholes) != Wormholes.None) wormholes++;
        }

        var lone = new[] { Wormholes.Alpha, Wormholes.Beta }
            .Count(kind => map.Values.Count(x => x.Details.Wormholes.HasFlag(kind)) == 1);

        return new Score(anomalies, wormholes, lone,
            balance.Imbalance(map.Select(x => KeyValuePair.Create(x.Key, x.Value.Value)).Concat(placed).ToDictionary()));
    }

    private sealed record Candidate(string Number, bool Red, SliceValue Value, TileDetails Details);

    private readonly record struct Score(int Anomalies, int Wormholes, int Lone, double Imbalance) : IComparable<Score>
    {
        public int CompareTo(Score other)
        {
            return (Anomalies, Wormholes, Lone, Imbalance)
                .CompareTo((other.Anomalies, other.Wormholes, other.Lone, other.Imbalance));
        }
    }
}
