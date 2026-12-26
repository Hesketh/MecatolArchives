namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// What a player can expect from the systems near their home
/// </summary>
/// <param name="Resources">Resources of the planets</param>
/// <param name="Influence">Influence of the planets</param>
/// <param name="OptimalResources">Resources counting only the planets that are better for resources than influence</param>
/// <param name="OptimalInfluence">Influence counting only the planets that are better for influence than resources</param>
public sealed record SliceValue(double Resources, double Influence, double OptimalResources, double OptimalInfluence,
    double Planets, double TechSpecialties, double Legendary, double Anomalies)
{
    public static SliceValue None { get; } = new(0, 0, 0, 0, 0, 0, 0, 0);

    public double OptimalTotal => OptimalResources + OptimalInfluence;

    /// <summary>
    /// The value of a single system. As is usual when judging slices, a planet is only counted for the higher of its
    /// resources and influence, as it is rarely spent on both. A planet with equal values counts half of each.
    /// </summary>
    public static SliceValue Of(TileDetails details)
    {
        double resources = 0, influence = 0, optimalResources = 0, optimalInfluence = 0;
        foreach (var planet in details.Planets)
        {
            resources += planet.Resources;
            influence += planet.Influence;

            if (planet.Resources > planet.Influence) optimalResources += planet.Resources;
            else if (planet.Influence > planet.Resources) optimalInfluence += planet.Influence;
            else
            {
                optimalResources += planet.Resources / 2.0;
                optimalInfluence += planet.Influence / 2.0;
            }
        }

        return new SliceValue(resources, influence, optimalResources, optimalInfluence,
            details.Planets.Count(x => !x.SpaceStation),
            details.Planets.Count(x => x.TechSpecialties != Data.TechSpecialties.None),
            details.Planets.Count(x => x.Legendary),
            details.Anomalies == Data.Anomalies.None ? 0 : 1);
    }

    public SliceValue Add(SliceValue other, double share)
    {
        return new SliceValue(
            Resources + other.Resources * share,
            Influence + other.Influence * share,
            OptimalResources + other.OptimalResources * share,
            OptimalInfluence + other.OptimalInfluence * share,
            Planets + other.Planets * share,
            TechSpecialties + other.TechSpecialties * share,
            Legendary + other.Legendary * share,
            Anomalies + other.Anomalies * share);
    }
}

/// <summary>
/// Judges how fair a map is, in the way of https://github.com/KeeganW/ti4
/// </summary>
/// <remarks>
/// A player's slice is the systems within two moves of their home. A system that is as close to several homes is shared
/// between them. The map is better the less the slices differ.
/// </remarks>
public sealed class MapBalance
{
    private const int SliceDistance = 2;

    // Resources, influence, planets and anomalies are weighted as by KeeganW. The others are our own addition.
    private static readonly (Func<SliceValue, double> Measure, double Weight)[] Weights =
    [
        (x => x.OptimalResources, 1),
        (x => x.OptimalInfluence, 1),
        (x => x.Planets, 0.25),
        (x => x.Anomalies, 1),
        (x => x.TechSpecialties, 0.5),
        (x => x.Legendary, 1)
    ];

    private readonly List<List<(int Index, double Share)>> _slices;

    /// <param name="tiles">What is recorded for each tile, for what the hyperlanes of the layout join</param>
    public MapBalance(MapLayout layout, IReadOnlyDictionary<string, TileDetails> tiles)
    {
        var homes = layout.Slots.Where(x => x.Kind == MapSlotKind.Home).ToList();
        var distances = homes.Select(x => Distances(layout, x, tiles)).ToList();
        _slices = homes.Select(_ => new List<(int, double)>()).ToList();

        foreach (var slot in layout.Slots.Where(x => x.Kind == MapSlotKind.Open))
        {
            var reached = distances.Where(x => x.ContainsKey(slot.Index)).Select(x => x[slot.Index]).ToList();
            if (reached.Count == 0) continue;

            var nearest = reached.Min();
            var owners = Enumerable.Range(0, homes.Count)
                .Where(x => distances[x].TryGetValue(slot.Index, out var distance) && distance == nearest)
                .ToList();
            foreach (var owner in owners)
                _slices[owner].Add((slot.Index, 1.0 / owners.Count));
        }
    }

    /// <returns>The slice of each player, in the order of the home positions of the layout</returns>
    public IReadOnlyList<SliceValue> Slices(IReadOnlyDictionary<int, SliceValue> systems)
    {
        return _slices.Select(slice => slice.Aggregate(SliceValue.None, (total, x) =>
            systems.TryGetValue(x.Index, out var value) ? total.Add(value, x.Share) : total)).ToList();
    }

    /// <returns>Zero for a perfectly even map, and higher the less even it is</returns>
    public double Imbalance(IReadOnlyDictionary<int, SliceValue> systems)
    {
        var slices = Slices(systems);
        var total = 0.0;
        foreach (var (measure, weight) in Weights)
        {
            var mean = slices.Average(measure);
            total += weight * slices.Sum(x => (measure(x) - mean) * (measure(x) - mean));
        }

        return total;
    }

    private static Dictionary<int, int> Distances(MapLayout layout, MapSlot home,
        IReadOnlyDictionary<string, TileDetails> tiles)
    {
        var distances = new Dictionary<int, int>();
        var frontier = new List<MapSlot> { home };
        for (var distance = 1; distance <= SliceDistance; distance++)
        {
            var next = new List<MapSlot>();
            foreach (var neighbour in frontier.SelectMany(x => layout.Neighbours(x, tiles)))
            {
                if (neighbour.Kind == MapSlotKind.Home || !distances.TryAdd(neighbour.Index, distance)) continue;
                next.Add(neighbour);
            }

            frontier = next;
        }

        return distances;
    }
}
