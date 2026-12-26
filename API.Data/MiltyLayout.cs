namespace Hesketh.MecatolArchives.API.Data;

/// <param name="Home">Where the home system goes</param>
/// <param name="Systems">Where each tile of the slice goes, in the order of <see cref="SliceGenerator"/></param>
public sealed record MiltyPosition(int Home, IReadOnlyList<int> Systems);

/// <summary>
/// The shape of the map for a Milty draft, where every player has a slice of the same size
/// </summary>
/// <remarks>
/// These are the maps of https://milty.shenanigans.be/, which close the gaps with hyperlanes when there are not six
/// players. They are numbered as in a map string, with 0 being the centre.
/// </remarks>
public sealed class MiltyLayout
{
    private const string MecatolRex = "18";

    private static readonly Dictionary<int, MiltyLayout> Layouts = new()
    {
        [3] = new MiltyLayout(
            [[19, 20, 7, 36, 9, 1], [25, 26, 11, 24, 13, 3], [31, 32, 15, 30, 17, 5]],
            [
                (2, "85A4"), (4, "85A0"), (6, "85A2"), (8, "87A0"), (10, "87A4"), (12, "87A2"), (14, "87A0"),
                (16, "87A4"), (18, "87A2"), (21, "83A1"), (22, "85A4"), (23, "83A2"), (27, "83A0"), (28, "85A0"),
                (29, "83A1"), (33, "83A2"), (34, "85A2"), (35, "83A0")
            ]),
        [4] = new MiltyLayout(
            [[19, 20, 7, 36, 8, 1], [22, 23, 9, 21, 11, 2], [28, 29, 13, 27, 14, 4], [31, 32, 15, 30, 17, 5]],
            [
                (3, "85A5"), (6, "85A2"), (10, "87A1"), (12, "87A5"), (16, "87A4"), (18, "87A2"), (24, "83A2"),
                (25, "85A5"), (26, "83A0"), (33, "83A2"), (34, "85A2"), (35, "83A0")
            ]),
        [5] = new MiltyLayout(
            [
                [19, 20, 7, 36, 8, 1], [22, 23, 9, 21, 10, 2], [25, 26, 11, 24, 13, 3], [31, 32, 15, 30, 16, 5],
                [34, 35, 17, 33, 18, 6]
            ],
            [(4, "85A0"), (12, "87A2"), (14, "87A0"), (27, "83A0"), (28, "85A0"), (29, "83A1")]),
        [6] = new MiltyLayout(
            [
                [19, 20, 7, 36, 8, 1], [22, 23, 9, 21, 10, 2], [25, 26, 11, 24, 12, 3], [28, 29, 13, 27, 14, 4],
                [31, 32, 15, 30, 16, 5], [34, 35, 17, 33, 18, 6]
            ],
            []),
        [7] = new MiltyLayout(
            [
                [37, 38, 19, 60, 8, 7], [22, 23, 9, 21, 10, 2], [25, 26, 11, 24, 12, 3], [49, 50, 28, 48, 29, 13],
                [52, 31, 30, 51, 15, 14], [55, 56, 16, 32, 17, 6], [58, 59, 35, 34, 36, 18]
            ],
            [(1, "83B0"), (4, "84B0"), (5, "89B0"), (20, "83B0"), (27, "84B0"), (33, "83B2")]),
        [8] = new MiltyLayout(
            [
                [37, 38, 19, 60, 20, 7], [40, 22, 21, 39, 9, 8], [43, 44, 10, 23, 11, 3], [46, 47, 26, 25, 27, 12],
                [49, 50, 28, 48, 29, 13], [52, 31, 30, 51, 15, 14], [55, 56, 16, 32, 17, 6], [58, 59, 35, 34, 36, 18]
            ],
            [(1, "87A1"), (2, "89B3"), (4, "87A4"), (5, "89B0"), (24, "83B2"), (33, "83B2")])
    };

    private readonly Dictionary<int, string> _hyperlanes;

    /// <param name="positions">The home of each player followed by the tiles of their slice, clockwise</param>
    /// <param name="hyperlanes">With how far each is turned</param>
    private MiltyLayout(int[][] positions, (int Index, string Tile)[] hyperlanes)
    {
        Positions = positions.Select(x => new MiltyPosition(x[0], x[1..])).ToList();
        _hyperlanes = hyperlanes.ToDictionary(x => x.Index, x => x.Tile);
    }

    /// <summary>
    /// Where players can be on the board, clockwise from the top
    /// </summary>
    public IReadOnlyList<MiltyPosition> Positions { get; }

    public static MiltyLayout For(int playerCount)
    {
        return Layouts.TryGetValue(playerCount, out var layout)
            ? layout
            : throw new ArgumentOutOfRangeException(nameof(playerCount));
    }

    /// <summary>
    /// The map string of this layout with the given tiles in its open and home positions
    /// </summary>
    public string ToMapString(IReadOnlyDictionary<int, string> tiles)
    {
        var homes = Positions.Select(x => x.Home).ToHashSet();
        var last = Positions.SelectMany(x => x.Systems.Append(x.Home)).Concat(_hyperlanes.Keys).Max();

        return string.Join(' ', Enumerable.Range(1, last)
            .Select(x => tiles.GetValueOrDefault(x)
                         ?? _hyperlanes.GetValueOrDefault(x)
                         ?? (homes.Contains(x) ? "0" : "-1"))
            .Prepend($"{{{MecatolRex}}}"));
    }
}
