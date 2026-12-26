namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Makes the slices that are chosen from in a Milty draft, in the way of https://milty.shenanigans.be/
/// </summary>
/// <remarks>
/// The tiles of a slice are in this order, looking from the home system towards Mecatol Rex:
/// <code>
///       4
///   3
///       1
///   0       2
///      Home
/// </code>
/// </remarks>
public static class SliceGenerator
{
    public const int TilesInSlice = 5;
    public const int BlueInSlice = 3;
    public const int RedInSlice = TilesInSlice - BlueInSlice;

    /// <summary>How many more slices than players there are, so that the last to choose still has a choice</summary>
    public const int SpareSlices = 2;

    // What Milty Draft uses unless told otherwise
    private const double MinInfluence = 4;
    private const double MinResources = 2.5;
    private const double MinTotal = 9;
    private const double MaxTotal = 13;

    private const int Attempts = 10;
    private const int ChangesPerAttempt = 2000;

    /// <summary>
    /// The places in a slice that are next to each other
    /// </summary>
    public static IReadOnlyList<(int, int)> Neighbours { get; } = [(0, 1), (0, 3), (1, 2), (1, 3), (1, 4), (3, 4)];

    public static int SlicesFor(int playerCount)
    {
        return playerCount + SpareSlices;
    }

    /// <returns>Why there cannot be a Milty draft with these tiles, or null if there can be</returns>
    public static string? FindShortage(int playerCount, IReadOnlyDictionary<string, TileDetails> available)
    {
        var usable = available.Where(x => MapGenerator.CanBePlaced(x.Key, x.Value)).ToList();
        var red = usable.Count(x => MapGenerator.IsRed(x.Value));
        var blue = usable.Count - red;

        var slices = SlicesFor(playerCount);
        var (blueNeeded, redNeeded) = (slices * BlueInSlice, slices * RedInSlice);
        return blue >= blueNeeded && red >= redNeeded
            ? null
            : $"{playerCount} players need {slices} slices, which take {blueNeeded} blue and {redNeeded} red tiles, " +
              $"but the chosen expansions only have {blue} blue and {red} red";
    }

    /// <summary>
    /// Makes slices at random. As far as the tiles allow, a slice has no more than one legendary planet or wormhole
    /// of a kind, is worth about as much as any other, and the slices have at least two of each wormhole between them.
    /// </summary>
    /// <exception cref="InvalidOperationException">There are not enough tiles</exception>
    public static IReadOnlyList<IReadOnlyList<string>> Generate(int playerCount,
        IReadOnlyDictionary<string, TileDetails> available, Random random)
    {
        if (FindShortage(playerCount, available) is { } shortage)
            throw new InvalidOperationException(shortage);

        var tiles = available.Where(x => MapGenerator.CanBePlaced(x.Key, x.Value))
            // So that the same seed gives the same slices
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new Candidate(x.Key, MapGenerator.IsRed(x.Value), SliceValue.Of(x.Value), x.Value))
            .ToList();
        var count = SlicesFor(playerCount);
        var alphaWanted = Math.Min(2, tiles.Count(x => x.Details.Wormholes.HasFlag(Wormholes.Alpha)));
        var betaWanted = Math.Min(2, tiles.Count(x => x.Details.Wormholes.HasFlag(Wormholes.Beta)));

        Candidate[]? best = null;
        var bestScore = double.MaxValue;
        for (var attempt = 0; attempt < Attempts && bestScore > 0; attempt++)
        {
            // Those that are used come first, with the blue tiles of a slice together and likewise the red
            var blue = tiles.Where(x => !x.Red).ToArray();
            var red = tiles.Where(x => x.Red).ToArray();
            random.Shuffle(blue);
            random.Shuffle(red);
            var score = Score(blue, red);

            for (var change = 0; change < ChangesPerAttempt && score > 0; change++)
            {
                var (pool, used) = random.Next(TilesInSlice) < BlueInSlice
                    ? (blue, count * BlueInSlice)
                    : (red, count * RedInSlice);
                var (from, to) = (random.Next(used), random.Next(pool.Length));
                (pool[from], pool[to]) = (pool[to], pool[from]);

                var changed = Score(blue, red);
                if (changed <= score) score = changed;
                else (pool[from], pool[to]) = (pool[to], pool[from]);
            }

            if (score >= bestScore) continue;
            bestScore = score;
            best = Enumerable.Range(0, count).SelectMany(x => Slice(blue, red, x)).ToArray();
        }

        return best!.Chunk(TilesInSlice).Select(x => Arrange(x, random)).ToList();

        double Score(Candidate[] blue, Candidate[] red)
        {
            double unwanted = 0, uneven = 0;
            int alphas = 0, betas = 0;
            for (var index = 0; index < count; index++)
            {
                int alpha = 0, beta = 0;
                var value = SliceValue.None;
                foreach (var tile in Slice(blue, red, index))
                {
                    if (tile.Details.Wormholes.HasFlag(Wormholes.Alpha)) alpha++;
                    if (tile.Details.Wormholes.HasFlag(Wormholes.Beta)) beta++;
                    value = value.Add(tile.Value, 1);
                }

                alphas += alpha;
                betas += beta;
                unwanted += Math.Max(0, alpha - 1) + Math.Max(0, beta - 1) + Math.Max(0, value.Legendary - 1);
                uneven += Math.Max(0, MinInfluence - value.OptimalInfluence)
                          + Math.Max(0, MinResources - value.OptimalResources)
                          + Math.Max(0, MinTotal - value.OptimalTotal)
                          + Math.Max(0, value.OptimalTotal - MaxTotal);
            }

            unwanted += Math.Max(0, alphaWanted - alphas) + Math.Max(0, betaWanted - betas);
            return unwanted * 1000 + uneven;
        }
    }

    private static IEnumerable<Candidate> Slice(Candidate[] blue, Candidate[] red, int index)
    {
        for (var i = 0; i < BlueInSlice; i++) yield return blue[index * BlueInSlice + i];
        for (var i = 0; i < RedInSlice; i++) yield return red[index * RedInSlice + i];
    }

    /// <summary>
    /// Keeps anomalies apart, which there is always a way to do as only the red tiles can have them
    /// </summary>
    private static IReadOnlyList<string> Arrange(Candidate[] slice, Random random)
    {
        do random.Shuffle(slice);
        while (Neighbours.Any(x => slice[x.Item1].Details.Anomalies != Anomalies.None
                                   && slice[x.Item2].Details.Anomalies != Anomalies.None));

        return slice.Select(x => x.Number).ToList();
    }

    /// <returns>Whether these could have been made by <see cref="Generate"/>, other than how even they are</returns>
    public static bool IsValid(int playerCount, IReadOnlyCollection<IReadOnlyCollection<string>> slices,
        IReadOnlyDictionary<string, TileDetails> available)
    {
        var tiles = slices.SelectMany(x => x).ToList();
        return slices.Count == SlicesFor(playerCount)
               && tiles.Distinct().Count() == tiles.Count
               && tiles.All(x => available.TryGetValue(x, out var details) && MapGenerator.CanBePlaced(x, details))
               && slices.All(x => x.Count == TilesInSlice
                                  && x.Count(y => MapGenerator.IsRed(available[y])) == RedInSlice);
    }

    private sealed record Candidate(string Number, bool Red, SliceValue Value, TileDetails Details);
}
