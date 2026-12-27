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

    /// <summary>
    /// Another layout with some of its open positions taken by hyperlanes
    /// </summary>
    private MapLayout(MapLayout layout, IReadOnlyDictionary<int, MapTile> hyperlanes)
    {
        PlayerCount = layout.PlayerCount;
        Slots = layout.Slots.Select(x => hyperlanes.TryGetValue(x.Index, out var tile)
            ? x with { Kind = MapSlotKind.Hyperlane, Number = tile.Number, Rotation = tile.Rotation }
            : x).ToList();
        _byPosition = Slots.ToDictionary(x => (x.Q, x.R));

        // As many as before in proportion to what is left
        var before = layout.Slots.Count(x => x.Kind == MapSlotKind.Open);
        RedTiles = (int)Math.Round(layout.RedTiles * (double)(before - hyperlanes.Count) / before);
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

    /// <summary>
    /// The layout that a map was most likely made for, as map strings do not say how many players they are for
    /// </summary>
    /// <param name="isHome">Whether a tile is a home system. Places for one that are not filled in are always known.</param>
    /// <param name="preferredCount">The number of players to choose when others would do as well</param>
    public static MapLayout Closest(IReadOnlyCollection<MapTile> map, Func<string, bool> isHome, int preferredCount)
    {
        var homes = map.Where(x => x.Number == null || isHome(x.Number)).Select(x => (x.Q, x.R)).ToHashSet();

        return Layouts.Values
            // Where the homes are only counts when there are any. A few stray tiles should not outweigh them.
            .OrderBy(x => x.WithoutPlace(map).Count() + (homes.Count == 0 ? 0 : x.HomeDifferences(homes)))
            .ThenBy(x => x.PlayerCount == preferredCount ? 0 : 1)
            .ThenBy(x => x.PlayerCount)
            .First();
    }

    /// <returns>The tiles of a map that this layout has no place for, and does not already have there</returns>
    public IEnumerable<MapTile> WithoutPlace(IEnumerable<MapTile> map)
    {
        return map.Where(x => x.Number != null && At(x.Q, x.R) switch
        {
            { Kind: MapSlotKind.Open or MapSlotKind.Home } => false,
            { Kind: MapSlotKind.Mecatol or MapSlotKind.Hyperlane } slot => slot.Number != x.Number || slot.Rotation != x.Rotation,
            _ => true
        });
    }

    private int HomeDifferences(IEnumerable<(int Q, int R)> homes)
    {
        var expected = Slots.Where(x => x.Kind == MapSlotKind.Home).Select(x => (x.Q, x.R)).ToHashSet();
        expected.SymmetricExceptWith(homes);
        return expected.Count;
    }

    /// <summary>
    /// This layout with the hyperlanes that have been placed on it as part of it, so that what they join is adjacent
    /// </summary>
    /// <param name="map">A map string of this layout</param>
    /// <param name="tiles">What is recorded for each tile, as that can make it a hyperlane</param>
    public MapLayout WithHyperlanes(string? map, IReadOnlyDictionary<string, TileDetails> tiles)
    {
        var hyperlanes = new Dictionary<int, MapTile>();
        foreach (var tile in MapString.Parse(map) ?? [])
            if (tile.Number != null && Hyperlanes.IsHyperlane(tile.Number, tiles.GetValueOrDefault(tile.Number))
                                    && At(tile.Q, tile.R) is { Kind: MapSlotKind.Open } slot)
                hyperlanes[slot.Index] = tile;

        return hyperlanes.Count == 0 ? this : new MapLayout(this, hyperlanes);
    }

    public MapSlot? At(int q, int r)
    {
        return _byPosition.GetValueOrDefault((q, r));
    }

    /// <summary>
    /// The systems that are adjacent to a position, including those reached along hyperlanes. Wormholes are not included.
    /// </summary>
    /// <param name="tiles">What is recorded for each tile, for what the hyperlanes join</param>
    public IEnumerable<MapSlot> Neighbours(MapSlot slot, IReadOnlyDictionary<string, TileDetails> tiles)
    {
        return Hyperlanes.Adjacent((slot.Q, slot.R), place => At(place.Q, place.R) is { } next && next.Kind != MapSlotKind.Unused
                ? new MapTile(next.Q, next.R, next.Number, next.Rotation)
                : null, tiles)
            .Select(x => At(x.Q, x.R)!);
    }

    /// <summary>
    /// The map string of this layout with the given tiles in its open and home positions
    /// </summary>
    /// <param name="tiles">Tiles that are turned are as given by <see cref="MapString.Token"/></param>
    public string ToMapString(IReadOnlyDictionary<int, string> tiles)
    {
        var tokens = Slots.Select(x => x.Kind switch
        {
            MapSlotKind.Mecatol => $"{{{x.Number}}}",
            MapSlotKind.Home => tiles.GetValueOrDefault(x.Index) ?? "0",
            MapSlotKind.Hyperlane => MapString.Token(x.Number!, x.Rotation),
            MapSlotKind.Open => tiles.GetValueOrDefault(x.Index) ?? "-1",
            _ => "-1"
        }).ToList();

        while (tokens[^1] == "-1")
            tokens.RemoveAt(tokens.Count - 1);

        return string.Join(' ', tokens);
    }

    /// <returns>The tiles of a map string that are in open or home positions of this layout, by position, as given by <see cref="MapString.Token"/></returns>
    public Dictionary<int, string> ReadTiles(string? map)
    {
        var tiles = new Dictionary<int, string>();
        foreach (var tile in MapString.Parse(map) ?? [])
            if (tile.Number != null && At(tile.Q, tile.R) is { Kind: MapSlotKind.Open or MapSlotKind.Home } slot)
                tiles[slot.Index] = MapString.Token(tile.Number, tile.Rotation);

        return tiles;
    }
}
