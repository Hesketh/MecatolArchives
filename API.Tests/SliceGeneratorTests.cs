using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class SliceGeneratorTests
{
    /// <summary>
    /// Made up tiles, of which enough are worth about what those of the game are
    /// </summary>
    internal static Dictionary<string, TileDetails> CreateTiles(int blue = 36, int red = 24)
    {
        var tiles = new Dictionary<string, TileDetails>();
        for (var i = 0; i < blue; i++)
            tiles[$"{1000 + i}"] = new TileDetails
            {
                Wormholes = i % 12 == 0 ? Wormholes.Alpha : i % 12 == 1 ? Wormholes.Beta : Wormholes.None,
                Planets = Enumerable.Range(0, 1 + i % 2).Select(x => new Planet
                {
                    Name = $"Planet {i}-{x}", Resources = 1 + i % 3, Influence = 1 + (i + x + 1) % 3,
                    Legendary = i % 15 == 0 && x == 0
                }).ToList()
            };
        for (var i = 0; i < red; i++)
            tiles[$"{2000 + i}"] = new TileDetails
            {
                Anomalies = i % 4 == 3 ? Anomalies.None : (Anomalies)(1 << (i % 4)),
                Wormholes = i % 8 == 3 ? Wormholes.Alpha : i % 8 == 7 ? Wormholes.Beta : Wormholes.None
            };
        return tiles;
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Slices_are_fair_and_keep_anomalies_apart(int players)
    {
        var tiles = CreateTiles();

        var slices = SliceGenerator.Generate(players, tiles, new Random(players));

        Assert.True(SliceGenerator.IsValid(players, slices, tiles));
        Assert.All(slices, slice =>
        {
            var details = slice.Select(x => tiles[x]).ToList();
            Assert.DoesNotContain(SliceGenerator.Neighbours, x =>
                details[x.Item1].Anomalies != Anomalies.None && details[x.Item2].Anomalies != Anomalies.None);
            Assert.InRange(details.Count(x => x.Wormholes == Wormholes.Alpha), 0, 1);
            Assert.InRange(details.Count(x => x.Wormholes == Wormholes.Beta), 0, 1);

            var value = details.Aggregate(SliceValue.None, (total, x) => total.Add(SliceValue.Of(x), 1));
            Assert.InRange(value.Legendary, 0, 1);
            Assert.InRange(value.OptimalTotal, 9, 13);
        });
        var all = slices.SelectMany(x => x).Select(x => tiles[x].Wormholes).ToList();
        Assert.True(all.Count(x => x == Wormholes.Alpha) >= 2);
        Assert.True(all.Count(x => x == Wormholes.Beta) >= 2);
    }

    [Theory]
    [InlineData(24, 16, true)]
    [InlineData(23, 16, false)]
    [InlineData(24, 15, false)]
    public void Six_players_need_eight_slices_worth_of_tiles(int blue, int red, bool enough)
    {
        var tiles = CreateTiles(blue, red);
        // None of these can be used
        tiles["1"] = new TileDetails { HomeSystem = true };
        tiles["18"] = new TileDetails();
        tiles["83A"] = new TileDetails();

        Assert.Equal(enough, SliceGenerator.FindShortage(6, tiles) == null);
        if (enough) Assert.Equal(8, SliceGenerator.Generate(6, tiles, new Random(1)).Count);
        else Assert.Throws<InvalidOperationException>(() => SliceGenerator.Generate(6, tiles, new Random(1)));
    }

    [Fact]
    public void Slices_that_were_not_made_from_the_tiles_are_not_valid()
    {
        var tiles = CreateTiles();
        List<List<string>> Make() => SliceGenerator.Generate(3, tiles, new Random(1)).Select(x => x.ToList()).ToList();

        var repeated = Make();
        repeated[0] = repeated[1];
        var unknown = Make();
        unknown[0][0] = "9999";
        var short_ = Make();
        short_.RemoveAt(0);

        Assert.True(SliceGenerator.IsValid(3, Make(), tiles));
        Assert.False(SliceGenerator.IsValid(3, repeated, tiles));
        Assert.False(SliceGenerator.IsValid(3, unknown, tiles));
        Assert.False(SliceGenerator.IsValid(3, short_, tiles));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Every_position_has_its_own_slice_in_front_of_it(int players)
    {
        var layout = MiltyLayout.For(players);
        Assert.Equal(players, layout.Positions.Count);

        // Each place is given a number to look for in the map string
        var placed = layout.Positions.SelectMany(x => x.Systems.Append(x.Home)).ToList();
        Assert.Equal(players * 6, placed.Distinct().Count());
        var map = MapString.Parse(layout.ToMapString(placed.ToDictionary(x => x, x => $"{1000 + x}")))!;
        Assert.Contains(map, x => x is { Q: 0, R: 0, Number: "18" });

        // Hyperlanes stand in for the parts of the map that are left out, so must join up what would have been adjacent
        foreach (var position in layout.Positions)
        {
            var places = position.Systems.Select(x => $"{1000 + x}").ToList();
            var besideHome = Joined(map, $"{1000 + position.Home}");
            Assert.All(places.Take(3), x => Assert.Contains(x, besideHome));
            foreach (var (a, b) in SliceGenerator.Neighbours)
                Assert.Contains(places[b], Joined(map, places[a]));
            Assert.Contains("18", Joined(map, places[4]));
        }
    }

    [Fact]
    public void An_unfilled_map_has_homes_and_gaps()
    {
        var map = MiltyLayout.For(3).ToMapString(new Dictionary<int, string>());

        Assert.Equal(3, MapString.Parse(map)!.Count(x => x.Number == null));
        Assert.StartsWith("{18} -1 85A4 ", map);
    }

    /// <returns>The tiles that are adjacent to another, including along hyperlanes</returns>
    private static HashSet<string> Joined(IReadOnlyList<MapTile> map, string number)
    {
        // Clockwise from the top, with the sides that each hyperlane joins before it is turned
        (int Q, int R)[] edges = [(1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1)];
        var lanes = new Dictionary<string, (int, int)[]>
        {
            ["83A"] = [(1, 4)], ["85A"] = [(1, 5)], ["87A"] = [(0, 2), (2, 4), (2, 5)],
            ["83B"] = [(0, 3), (0, 2), (3, 5)], ["84B"] = [(0, 3), (0, 4), (1, 3)], ["89B"] = [(0, 3), (0, 4)]
        };

        var tiles = map.ToDictionary(x => (x.Q, x.R));
        var found = new HashSet<string>();
        for (var edge = 0; edge < edges.Length; edge++)
            Follow(map.Single(x => x.Number == number), edge);
        return found;

        void Follow(MapTile from, int edge)
        {
            if (!tiles.TryGetValue((from.Q + edges[edge].Q, from.R + edges[edge].R), out var next)) return;
            if (!lanes.TryGetValue(next.Number!, out var joins))
            {
                found.Add(next.Number!);
                return;
            }

            var entry = (edge + 3) % 6;
            foreach (var (a, b) in joins)
            {
                var (start, end) = ((a + next.Rotation) % 6, (b + next.Rotation) % 6);
                if (start == entry) Follow(next, end);
                else if (end == entry) Follow(next, start);
            }
        }
    }
}
