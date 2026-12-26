using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class MapGeneratorTests
{
    // What the hyperlanes of the game join is known without recording it
    private static readonly Dictionary<string, TileDetails> NoTiles = [];

    /// <summary>
    /// Made up tiles in roughly the mix of the base game and Prophecy of Kings
    /// </summary>
    private static Dictionary<string, TileDetails> CreateTiles(int blue = 36, int anomalies = 14, int empty = 6)
    {
        var tiles = new Dictionary<string, TileDetails>();
        for (var i = 0; i < blue; i++)
            tiles[$"{100 + i}"] = new TileDetails
            {
                Planets = Enumerable.Range(0, 1 + i % 2).Select(x => new Planet
                    { Name = $"Planet {i}-{x}", Resources = i % 5, Influence = (i * 3 + x) % 5 }).ToList()
            };
        for (var i = 0; i < anomalies; i++)
            tiles[$"{200 + i}"] = new TileDetails { Anomalies = (Anomalies)(1 << (i % 4)) };
        for (var i = 0; i < empty; i++)
            tiles[$"{300 + i}"] = new TileDetails { Wormholes = i < 4 ? (Wormholes)(1 << (i % 2)) : Wormholes.None };
        return tiles;
    }

    private static IEnumerable<(string, string)> Adjacent(MapLayout layout, Dictionary<int, string> map)
    {
        return layout.Slots.Where(x => map.ContainsKey(x.Index))
            .SelectMany(x => layout.Neighbours(x, NoTiles)
                .Where(y => map.ContainsKey(y.Index))
                .Select(y => (map[x.Index], map[y.Index])));
    }

    [Theory]
    [InlineData(3, 24)]
    [InlineData(4, 32)]
    [InlineData(5, 31)]
    [InlineData(6, 30)]
    [InlineData(7, 47)]
    [InlineData(8, 52)]
    public void A_random_map_is_full_and_keeps_anomalies_apart(int players, int open)
    {
        var layout = MapLayout.For(players);
        var tiles = CreateTiles();

        var map = MapGenerator.Generate(layout, tiles, new Random(players));

        Assert.Equal(players, layout.Slots.Count(x => x.Kind == MapSlotKind.Home));
        Assert.Equal(open, map.Count);
        Assert.Equal(open, map.Values.Distinct().Count());
        Assert.DoesNotContain(Adjacent(layout, map), x =>
            tiles[x.Item1].Anomalies != Anomalies.None && tiles[x.Item2].Anomalies != Anomalies.None);
        Assert.DoesNotContain(Adjacent(layout, map), x => (tiles[x.Item1].Wormholes & tiles[x.Item2].Wormholes) != 0);
    }

    [Fact]
    public void Anomalies_are_next_to_each_other_when_there_is_no_other_way()
    {
        var layout = MapLayout.For(6);
        // Only ten tiles are not anomalies, so most of the map has to be
        var tiles = CreateTiles(blue: 10, anomalies: 25, empty: 0);

        var map = MapGenerator.Generate(layout, tiles, new Random(1));

        Assert.Equal(30, map.Count);
    }

    [Fact]
    public void A_random_map_is_more_even_than_one_filled_without_care()
    {
        var layout = MapLayout.For(6);
        var tiles = CreateTiles();
        var balance = new MapBalance(layout, tiles);
        double Imbalance(IReadOnlyDictionary<int, string> map) =>
            balance.Imbalance(map.ToDictionary(x => x.Key, x => SliceValue.Of(tiles[x.Value])));

        var careless = layout.Slots.Where(x => x.Kind == MapSlotKind.Open).Zip(tiles.Keys)
            .ToDictionary(x => x.First.Index, x => x.Second);
        var made = MapGenerator.Generate(layout, tiles, new Random(1));

        Assert.True(Imbalance(made) < Imbalance(careless) / 4);
    }

    [Fact]
    public void Home_systems_and_tiles_with_their_own_place_are_left_out()
    {
        var tiles = CreateTiles();
        tiles["1"] = new TileDetails { HomeSystem = true };
        tiles["18"] = new TileDetails { Planets = [new Planet { Name = "Mecatol Rex" }] };
        tiles["82A"] = new TileDetails();
        tiles["83A"] = new TileDetails();

        var map = MapGenerator.Generate(MapLayout.For(8), tiles, new Random(1));

        Assert.Empty(map.Values.Intersect(["1", "18", "82A", "83A"]));
    }

    [Fact]
    public void Too_few_tiles_are_refused()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MapGenerator.Generate(MapLayout.For(6), CreateTiles(blue: 5, anomalies: 5), new Random(1)));
    }

    [Fact]
    public void A_planet_counts_for_the_higher_of_its_values()
    {
        var value = SliceValue.Of(new TileDetails
        {
            Planets =
            [
                new Planet { Name = "a", Resources = 3, Influence = 1 },
                new Planet { Name = "b", Resources = 1, Influence = 2 },
                new Planet { Name = "c", Resources = 1, Influence = 1 }
            ]
        });

        Assert.Equal((3.5, 2.5, 5, 4), (value.OptimalResources, value.OptimalInfluence, value.Resources, value.Influence));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void A_map_string_keeps_every_tile_in_its_place(int players)
    {
        var layout = MapLayout.For(players);
        var map = MapGenerator.Generate(layout, CreateTiles(), new Random(1));
        // One left unfilled
        map.Remove(map.Keys.Max());

        var text = layout.ToMapString(map);

        Assert.Equal(map, layout.ReadTiles(text));
        Assert.StartsWith("{18} ", text);
    }

    [Fact]
    public void A_map_string_keeps_home_systems_that_have_been_placed()
    {
        var layout = MapLayout.For(6);
        var home = layout.Slots.First(x => x.Kind == MapSlotKind.Home).Index;
        var map = new Dictionary<int, string> { [home] = "1", [1] = "19" };

        Assert.Equal(map, layout.ReadTiles(layout.ToMapString(map)));
    }

    [Fact]
    public void Hyperlanes_join_the_systems_at_their_ends()
    {
        var layout = MapLayout.For(7);
        foreach (var slot in layout.Slots.Where(x => x.Kind is MapSlotKind.Open or MapSlotKind.Home))
        foreach (var neighbour in layout.Neighbours(slot, NoTiles))
            Assert.Contains(slot, layout.Neighbours(neighbour, NoTiles));

        // Position 37 and 14 are two columns apart, with the hyperlane at 13 between them
        Assert.Contains(layout.Slots, x => layout.Neighbours(x, NoTiles)
            .Any(y => Math.Max(Math.Abs(x.Q - y.Q), Math.Abs(x.R - y.R)) > 1));
    }
}
