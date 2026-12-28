using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Maps that do not follow the standard layout for their number of players
/// </summary>
public sealed class MapShapeTests
{
    private static readonly Dictionary<string, TileDetails> NoTiles = [];

    // Those of the factions in the scenarios
    private static readonly HashSet<string> Homes = ["1", "4", "5", "6", "8", "10", "14", "17", "53", "57"];

    /// <summary>
    /// The maps of the Twilight Codex, most of which have a shape of their own
    /// </summary>
    public static TheoryData<string, int, string> CodexMaps => new()
    {
        { "Ordinian", 6, "{42} 32 43 25 47 33 36 19 37 28 21 48 29 27 24 38 30 40 22 10 50 26 4 49 45 17 35 31 5 44 39 8 41 34 6 20 23" },
        { "Right Cat Soup", 6, "44 47 22 41 40 24 19 21 32 45 50 39 38 34 43 29 49 28 0 42 26 0 23 20 0 27 37 0 48 25 0 35 36 0 46 30" },
        { "Three's a Crowd", 3, "41 86B5 40 84B4 42 91A0 0 20 88B0 21 0 23 83B5 61 0 19 85B4 22 -1 -1 65 68 44 -1 -1 -1 66 67 79 -1 -1 -1 63 75 45 -1" },
        { "Chokepoint", 4, "68 91A5 88B4 89A5 84B5 83B4 65 72 62 64 67 35 66 38 45 26 63 69 85A3 43 0 87B3 48 47 46 0 39 86A0 74 0 90B2 77 50 49 0 25" },
        { "Race for Mecatol", 5, "{68} 87A4 89B5 83B0 0 84B0 91B1 88A5 80 0 40 33 21 25 72 30 39 0 43 18 66 45 38 76 26 0 71 77 67 47 74 0 64 75 35 44 65" },
        { "Won't You Be My Neighbor?", 6, "22 75 63 38 76 33 0 42 0 44 0 80 0 68 0 45 0 43 64 21 61 39 73 36 66 19 37 40 49 48 26 31 24 65 60 35" },
        { "Magi's Madness", 7, "{85A2} 70 84A2 0 83A2 69 0 62 42 90B1 36 27 34 65 68 46 76 74 75 0 88B5 26 44 37 66 25 43 48 19 18 78 35 61 79 49 64 45 29 80 50 67 33 0 22 87B3 86A5 73 0 38 77 39 40 41 59 0 47 72 24 0 28 91B1" },
        { "Junk Yard Doggo", 8, "{46} 47 18 50 41 77 43 86A3 39 40 49 79 21 34 31 64 48 26 25 0 87A3 76 75 66 65 24 62 19 73 74 36 69 20 70 30 32 88A3 85A3 84A3 68 0 67 78 0 42 59 0 61 27 0 37 72 0 23 35 0 38 28 0 33 83A3" },
        { "Liberation of Ordinian", 6, "{-1} 21 35 49 63 48 70 68 60 78 76 25 66 30 72 27 26 22 75 1 74 67 8 62 79 14 31 29 53 41 34 17 65 45 57 64 46" },
    };

    private static MapLayout LayoutOf(int players, string map)
    {
        return MapLayout.For(players, MapString.Parse(map)!, Homes.Contains);
    }

    private static List<MapSlot> HomesOf(MapLayout layout)
    {
        return layout.Slots.Where(x => x.Kind == MapSlotKind.Home).ToList();
    }

    [Theory]
    [MemberData(nameof(CodexMaps))]
    public void Nothing_is_lost_when_a_map_is_opened_and_saved(string name, int players, string text)
    {
        var map = MapString.Parse(text)!;
        var layout = LayoutOf(players, text);

        var saved = layout.ToMapString(layout.ReadTiles(text));

        Assert.True(map.SequenceEqual(MapString.Parse(saved)!), name);
        Assert.Equal(players, HomesOf(layout).Count);
        Assert.All(HomesOf(layout), x => Assert.Contains(map, y =>
            (y.Q, y.R) == (x.Q, x.R) && (y.Number == null || Homes.Contains(y.Number))));
        // Opening it again gives the same shape
        Assert.Equal(layout.Slots, LayoutOf(players, saved).Slots);
    }

    [Theory]
    [MemberData(nameof(CodexMaps))]
    public void Importing_a_map_finds_its_players_and_shape(string name, int players, string text)
    {
        var layout = MapLayout.Find(MapString.Parse(text)!, Homes.Contains, 6);

        Assert.True(players == layout.PlayerCount, name);
        Assert.Equal(LayoutOf(players, text).Slots, layout.Slots);
    }

    [Theory]
    [MemberData(nameof(CodexMaps))]
    public void Every_player_has_a_slice(string name, int players, string text)
    {
        var layout = LayoutOf(players, text).WithHyperlanes(text, NoTiles);
        var systems = layout.Slots.Where(x => x.Kind == MapSlotKind.Open)
            .ToDictionary(x => x.Index, _ => SliceValue.None with { Planets = 1 });

        var slices = new MapBalance(layout, NoTiles).Slices(systems);

        Assert.Equal(players, slices.Count);
        Assert.True(slices.All(x => x.Planets > 0), name);
    }

    [Theory]
    [MemberData(nameof(CodexMaps))]
    public void A_draft_puts_home_systems_where_the_map_has_them(string name, int players, string text)
    {
        var layout = LayoutOf(players, text);
        var homes = HomesOf(layout).Select(x => x.Index).ToList();
        var tiles = layout.ReadTiles(text);
        foreach (var home in homes) tiles.Remove(home);

        var people = Enumerable.Range(0, players).Select(x => new Person { Identifier = Guid.NewGuid(), Name = $"{x}" }).ToList();
        var factions = people.Select((_, i) => new Faction { Identifier = Guid.NewGuid(), HomeTile = $"{2000 + i}" }).ToList();
        var draft = new Draft
        {
            Map = layout.ToMapString(tiles), Players = people, Factions = factions,
            Picks = people.SelectMany((x, i) => new[]
            {
                new DraftPick(2 * i + 1, x.Identifier, DraftCategory.Position, i + 1, null),
                new DraftPick(2 * i + 2, x.Identifier, DraftCategory.Faction, 0, factions[i].Identifier)
            }).ToList()
        };

        Assert.True(homes.SequenceEqual(draft.Homes), name);
        var built = MapString.Parse(draft.BuildMap())!;
        var expected = MapString.Parse(text)!.Select(x => homes.IndexOf(layout.At(x.Q, x.R)!.Index) is >= 0 and var i
            ? x with { Number = $"{2000 + i}", Rotation = 0 }
            : x);
        Assert.Equal(expected, built);
    }

    [Fact]
    public void A_standard_map_keeps_the_standard_layout()
    {
        var text = CodexMaps.Select(x => x.Data).First(x => x.Item1 == "Right Cat Soup").Item3;

        Assert.Same(MapLayout.For(6), LayoutOf(6, text));
        // Nor does one that has not been given homes, as there is nothing else to go by
        Assert.Same(MapLayout.For(6), LayoutOf(6, "{40} 18 41"));
        Assert.Same(MapLayout.For(3), LayoutOf(3, "{18} 1000 1001 1002"));
    }

    [Fact]
    public void The_home_systems_of_factions_that_nobody_plays_are_tiles_like_any_other()
    {
        // Three homes in the first ring, and one that is taken between them
        const string text = "{18} 0 1 0 50 0 51";
        var layout = LayoutOf(3, text);

        Assert.Equal([1, 3, 5], HomesOf(layout).Select(x => x.Index));
        Assert.Equal(MapSlotKind.Open, layout.Slots[2].Kind);
    }

    private const string Subjugation = "{112} 111 35 115 105 99 106 116 9000 39 9000 40 9000 109 9000 101 9000 79 9000 0 107 68 0 97 117 0 110 114 0 75 100 0 113 98 0 37 77";

    // Those of the second ring that are not next to another
    private static readonly int[] MinorHomes = [8, 10, 12, 14, 16, 18];

    private static bool IsHome(string number) => number == MapLayout.AnyHome || Homes.Contains(number);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 3)]
    [InlineData(0, 6)]
    [InlineData(3, 0)]
    [InlineData(3, 3)]
    [InlineData(6, 0)]
    [InlineData(6, 1)]
    [InlineData(6, 6)]
    public void Home_systems_can_be_anywhere_as_well_as_where_the_players_are(int players, int others)
    {
        var expected = MapLayout.For(6).WithMecatolRex("112");
        var tiles = expected.ReadTiles(Subjugation);
        foreach (var (place, home) in HomesOf(expected).Take(players).Select(x => x.Index).Concat(MinorHomes.Take(others)).Zip(Homes))
            tiles[place] = home;
        var text = expected.ToMapString(tiles);

        var layout = MapLayout.For(6, MapString.Parse(text)!, IsHome);

        Assert.Equal(expected.Slots, layout.Slots);
        Assert.Equal(text, layout.ToMapString(layout.ReadTiles(text)));
        Assert.Equal(expected.Slots, MapLayout.Find(MapString.Parse(text)!, IsHome, 3).Slots);
    }

    [Fact]
    public void Other_home_systems_are_not_part_of_a_draft()
    {
        var people = Enumerable.Range(0, 6).Select(x => new Person { Identifier = Guid.NewGuid(), Name = $"{x}" }).ToList();
        var draft = new Draft { Map = Subjugation, Players = people };

        Assert.Equal(HomesOf(MapLayout.For(6)).Select(x => x.Index), draft.Homes);
        Assert.Equal(Subjugation, draft.BuildMap());
    }

    [Fact]
    public void Random_tiles_go_around_home_systems_that_have_been_placed()
    {
        var tiles = Enumerable.Range(0, 60).ToDictionary(x => $"{3000 + x}", x => new TileDetails
        {
            Planets = x < 40 ? [new Planet { Name = $"{x}", Resources = x % 4 }] : []
        });
        var layout = MapLayout.For(6, MapString.Parse(Subjugation)!, IsHome);

        var map = MapGenerator.Generate(layout, tiles, new Random(1), MinorHomes.ToDictionary(x => x, _ => SliceValue.None));

        Assert.Equal(24, map.Count);
        Assert.DoesNotContain(map.Keys, MinorHomes.Contains);
        // As many red tiles as before in proportion
        Assert.Equal(10, map.Values.Count(x => MapGenerator.IsRed(tiles[x])));
    }

    [Fact]
    public void The_Mecatol_Rex_of_Thunders_Edge_is_like_the_other()
    {
        const string text = "{112} 35 30 98 34 113 101 109 47 37 44 110 49 27 48 38 46 28 43 0 42 100 0 40 105 0 39 111 0 114 99 0 29 115 0 26 107";
        var layout = LayoutOf(6, text);

        Assert.Equal(MapLayout.For(6).Slots.Skip(1), layout.Slots.Skip(1));
        Assert.Equal((MapSlotKind.Mecatol, "112"), (layout.Slots[0].Kind, layout.Slots[0].Number));
        Assert.Equal(text, layout.ToMapString(layout.ReadTiles(text)));
        Assert.Equal(layout.Slots, MapLayout.Find(MapString.Parse(text)!, Homes.Contains, 3).Slots);
        Assert.Empty(MapLayout.For(6).WithoutPlace(MapString.Parse(text)!));
        Assert.False(MapGenerator.CanBePlaced("112", null));
        // The usual one is kept for everything else
        Assert.Equal("18", MapLayout.For(6).MecatolRexTile);
        // Away from the centre, and without the centre being given in braces
        Assert.Equal("41", MapString.Parse("41 112 40")![0].Number);
    }

    [Fact]
    public void Places_that_the_map_leaves_out_are_not_filled_at_random()
    {
        var text = CodexMaps.Select(x => x.Data).First(x => x.Item1 == "Three's a Crowd").Item3;
        var layout = LayoutOf(3, text).WithHyperlanes(text, NoTiles);
        var tiles = Enumerable.Range(0, 60).ToDictionary(x => $"{3000 + x}", x => new TileDetails
        {
            Planets = x < 40 ? [new Planet { Name = $"{x}", Resources = x % 4 }] : []
        });

        var map = MapGenerator.Generate(layout, tiles, new Random(1));

        // 37 places, less nine left out, three homes, six hyperlanes and Mecatol Rex
        Assert.Equal(18, map.Count);
        Assert.Equal(9, layout.Slots.Count(x => x.Kind == MapSlotKind.Unused));
    }
}
