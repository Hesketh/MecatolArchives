namespace Hesketh.MecatolArchives.API.Data;

public enum MapSlotKind
{
    /// <summary>The centre of the map</summary>
    Mecatol,

    /// <summary>Where a player's home system goes</summary>
    Home,

    /// <summary>Where a system tile can be placed</summary>
    Open,

    /// <summary>A hyperlane that is part of the layout</summary>
    Hyperlane,

    /// <summary>Within the rings of the map, but with nothing there for this number of players</summary>
    Unused
}

/// <param name="Index">The position in the map string, with 0 being the centre</param>
/// <param name="Number">The tile that is always here, for the centre and hyperlanes</param>
public sealed record MapSlot(int Index, int Q, int R, MapSlotKind Kind, string? Number = null, int Rotation = 0);

/// <summary>
/// The shape of the map for a number of players
/// </summary>
/// <remarks>
/// The positions are those of the standard layouts of https://github.com/KeeganW/ti4. The number of red backed tiles
/// keeps roughly the proportion that players are dealt when building a map in the rules.
/// </remarks>
public sealed class MapLayout
{
    public const int MinPlayers = 3;
    public const int MaxPlayers = 8;

    private const string MecatolRex = "18";

    // The sides of a tile, clockwise from the top
    private static readonly (int Q, int R)[] Edges = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)];

    // The pairs of sides joined by each hyperlane, before it is turned
    private static readonly Dictionary<string, (int, int)[]> Lanes = new()
    {
        ["83A"] = [(1, 4)],
        ["84A"] = [(2, 5)],
        ["85A"] = [(1, 5)],
        ["86A"] = [(1, 5)],
        ["87A"] = [(0, 2), (2, 4), (2, 5)],
        ["88A"] = [(0, 4), (1, 4), (2, 4)]
    };

    private static readonly Dictionary<int, MapLayout> Layouts = new[]
    {
        new MapLayout(3, 3, [22, 28, 34], 6, unused: [19, 20, 24, 25, 26, 30, 31, 32, 36]),
        new MapLayout(4, 3, [23, 27, 32, 36], 12),
        new MapLayout(5, 3, [21, 25, 28, 31, 35], 11),
        new MapLayout(6, 3, [19, 22, 25, 28, 31, 34], 12),
        new MapLayout(7, 4, [37, 40, 43, 46, 52, 55, 58], 16,
            hyperlanes: [(13, "86A"), (27, "88A"), (29, "87A"), (48, "83A"), (49, "85A"), (50, "84A")]),
        new MapLayout(8, 4, [37, 40, 43, 46, 49, 52, 55, 58], 18)
    }.ToDictionary(x => x.PlayerCount);

    private readonly Dictionary<(int, int), MapSlot> _byPosition;

    private MapLayout(int playerCount, int rings, int[] homes, int redTiles, int[]? unused = null,
        (int Index, string Number)[]? hyperlanes = null)
    {
        PlayerCount = playerCount;
        RedTiles = redTiles;

        var count = 1 + 3 * rings * (rings + 1);
        Slots = MapString.Positions().Take(count).Select((position, index) =>
        {
            var (q, r) = position;
            if (index == 0) return new MapSlot(index, q, r, MapSlotKind.Mecatol, MecatolRex);
            if (homes.Contains(index)) return new MapSlot(index, q, r, MapSlotKind.Home);
            if (unused?.Contains(index) == true) return new MapSlot(index, q, r, MapSlotKind.Unused);

            var lane = hyperlanes?.FirstOrDefault(x => x.Index == index).Number;
            return lane == null
                ? new MapSlot(index, q, r, MapSlotKind.Open)
                : new MapSlot(index, q, r, MapSlotKind.Hyperlane, lane);
        }).ToList();
        _byPosition = Slots.ToDictionary(x => (x.Q, x.R));
    }

    public int PlayerCount { get; }

    /// <summary>
    /// How many of the open positions a random map fills with red backed tiles
    /// </summary>
    public int RedTiles { get; }

    public IReadOnlyList<MapSlot> Slots { get; }

    public static MapLayout For(int playerCount)
    {
        return Layouts.TryGetValue(playerCount, out var layout)
            ? layout
            : throw new ArgumentOutOfRangeException(nameof(playerCount));
    }

    public MapSlot? At(int q, int r)
    {
        return _byPosition.GetValueOrDefault((q, r));
    }

    /// <summary>
    /// The systems that are adjacent to a position, including those reached along hyperlanes. Wormholes are not included.
    /// </summary>
    public IEnumerable<MapSlot> Neighbours(MapSlot slot)
    {
        var found = new HashSet<MapSlot>();
        var followed = new HashSet<(int, int)>();
        for (var edge = 0; edge < Edges.Length; edge++)
            Follow(slot, edge);

        found.Remove(slot);
        return found;

        void Follow(MapSlot from, int edge)
        {
            var next = At(from.Q + Edges[edge].Q, from.R + Edges[edge].R);
            if (next == null || next.Kind == MapSlotKind.Unused) return;
            if (next.Kind != MapSlotKind.Hyperlane)
            {
                found.Add(next);
                return;
            }

            // The side of the hyperlane that was entered by
            var entry = (edge + 3) % 6;
            if (!followed.Add((next.Index, entry))) return;

            foreach (var (a, b) in Lanes[next.Number!])
            {
                var (start, end) = ((a + next.Rotation) % 6, (b + next.Rotation) % 6);
                if (start == entry) Follow(next, end);
                else if (end == entry) Follow(next, start);
            }
        }
    }

    /// <summary>
    /// The map string of this layout with the given tiles in its open and home positions
    /// </summary>
    public string ToMapString(IReadOnlyDictionary<int, string> tiles)
    {
        var tokens = Slots.Select(x => x.Kind switch
        {
            MapSlotKind.Mecatol => $"{{{x.Number}}}",
            MapSlotKind.Home => tiles.GetValueOrDefault(x.Index) ?? "0",
            MapSlotKind.Hyperlane => $"{x.Number}{x.Rotation}",
            MapSlotKind.Open => tiles.GetValueOrDefault(x.Index) ?? "-1",
            _ => "-1"
        }).ToList();

        while (tokens[^1] == "-1")
            tokens.RemoveAt(tokens.Count - 1);

        return string.Join(' ', tokens);
    }

    /// <returns>The tiles of a map string that are in open or home positions of this layout, by position</returns>
    public Dictionary<int, string> ReadTiles(string? map)
    {
        var tiles = new Dictionary<int, string>();
        foreach (var tile in MapString.Parse(map) ?? [])
            if (tile.Number != null && At(tile.Q, tile.R) is { Kind: MapSlotKind.Open or MapSlotKind.Home } slot)
                tiles[slot.Index] = tile.Number;

        return tiles;
    }
}
